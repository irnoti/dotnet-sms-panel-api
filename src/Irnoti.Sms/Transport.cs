using System.Text.RegularExpressions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace Irnoti.Sms;

/// <summary>A file for multipart endpoints (phonebook CSV, email contacts, speech-to-text audio…).</summary>
public sealed record FileUpload(string Name, byte[] Data, string ContentType = "application/octet-stream")
{
    public FileUpload(string name, string text, string contentType = "text/plain") : this(name, Encoding.UTF8.GetBytes(text), contentType) { }
}

/// <summary>Static description of one endpoint; produced by the generator.</summary>
internal sealed record Op(string Method, string Path, string[] Query);

internal sealed record Reply(string ContentType, byte[] Body)
{
    public JsonNode? ToNode()
    {
        if (Body.Length == 0) return null;
        var text = Encoding.UTF8.GetString(Body);
        if (ContentType.Length == 0 || ContentType.Contains("json", StringComparison.OrdinalIgnoreCase))
        {
            try { return JsonNode.Parse(text); } catch (JsonException) { }
        }
        return JsonValue.Create(text);
    }
}

internal sealed class Transport
{
    internal const string DefaultBaseUrl = "https://api.irnoti.com";
    private readonly string _apiKey;
    private readonly string _base;
    // The only POST endpoints where the server deduplicates on Idempotency-Key.
    private static readonly Regex IdempotentPaths = new("^/(sms/(send|pattern|sos)|project-sms/(send|pattern)|email/send|botbuilder/bots/[^/]+/(send|otp)|number-banks/send|video/jobs)$", RegexOptions.Compiled);

    private static readonly TimeSpan MaxRetryAfter = TimeSpan.FromSeconds(10);

    private readonly int _retries;
    private readonly HttpClient _http;

    public Transport(string apiKey, string baseUrl, int retries, HttpClient http)
    {
        _apiKey = apiKey;
        _base = baseUrl.TrimEnd('/');
        _retries = retries;
        _http = http;
    }

    private static readonly JsonSerializerOptions Json = new() { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull };

    /// <summary>Calls a generated operation: fills the path, then sorts <paramref name="args"/> into query / headers / files / JSON body.</summary>
    public async Task<Reply> CallAsync(Op op, string[] pathArgs, object? args, (string Field, FileUpload File)[] files, CancellationToken ct)
    {
        var path = op.Path;
        foreach (var a in pathArgs)
        {
            var i = path.IndexOf('{');
            var j = path.IndexOf('}');
            if (i < 0 || j < i) break;
            path = path[..i] + Uri.EscapeDataString(a) + path[(j + 1)..];
        }
        JsonObject map;
        if (args is null) map = new JsonObject();
        else
        {
            var node = args as JsonNode ?? JsonSerializer.SerializeToNode(args, Json);
            map = node as JsonObject ?? throw new ArgumentException("args must be an object (anonymous type, dictionary or JsonObject)", nameof(args));
        }
        var readOnly = op.Method is "GET" or "HEAD";
        var query = new List<(string, string)>();
        var body = new JsonObject();
        var headers = new List<(string, string)>();
        foreach (var (k, v) in map.ToList())
        {
            if (v is null) continue;
            if (k == "idempotencyKey")
            {
                if (v is JsonValue iv && iv.TryGetValue<string>(out var key)) headers.Add(("Idempotency-Key", key));
            }
            else if (readOnly || op.Query.Contains(k)) AddQuery(k, v, query);
            else { map.Remove(k); body[k] = v; }
        }
        return await SendAsync(op.Method, path, query, headers, body, files, op.Method is "POST" or "PUT" or "PATCH", ct).ConfigureAwait(false);
    }

    public Task<Reply> RawAsync(string method, string path, IEnumerable<(string, string)>? query, JsonNode? body, CancellationToken ct)
    {
        var m = method.ToUpperInvariant();
        var b = body as JsonObject;
        return SendAsync(m, path, (query ?? Array.Empty<(string, string)>()).ToList(), new List<(string, string)>(), b ?? new JsonObject(), Array.Empty<(string, FileUpload)>(), body is not null, ct, body);
    }

    private static void AddQuery(string k, JsonNode v, List<(string, string)> q)
    {
        switch (v)
        {
            case JsonArray a: foreach (var x in a) if (x is not null) AddQuery(k, x, q); break;
            case JsonValue jv when jv.TryGetValue<string>(out var s): q.Add((k, s)); break;
            default: q.Add((k, v.ToJsonString())); break;
        }
    }

    private async Task<Reply> SendAsync(string method, string path, List<(string, string)> query, List<(string, string)> headers, JsonObject body,
        (string Field, FileUpload File)[] files, bool sendBody, CancellationToken ct, JsonNode? rawBody = null)
    {
        var url = _base + "/v1" + path;
        if (query.Count > 0) url += "?" + string.Join("&", query.Select(p => Uri.EscapeDataString(p.Item1) + "=" + Uri.EscapeDataString(p.Item2)));
        var idempotent = headers.Any(h => h.Item1 == "Idempotency-Key");
        // A network error or 5xx leaves the outcome unknown: only calls safe to repeat are sent again.
        var repeatable = method is "GET" or "HEAD" || (idempotent && IdempotentPaths.IsMatch(path));
        var attempts = 1 + _retries;
        Exception? last = null;
        for (var i = 0; i < attempts; i++)
        {
            using var req = new HttpRequestMessage(new HttpMethod(method), url);
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
            req.Headers.Accept.ParseAdd("application/json");
            foreach (var (k, v) in headers) req.Headers.TryAddWithoutValidation(k, v);
            if (files.Length > 0)
            {
                var form = new MultipartFormDataContent();
                foreach (var (k, v) in body) form.Add(new StringContent(v is JsonValue jv && jv.TryGetValue<string>(out var s) ? s : v?.ToJsonString() ?? ""), k);
                foreach (var (field, f) in files)
                {
                    var part = new ByteArrayContent(f.Data);
                    part.Headers.ContentType = MediaTypeHeaderValue.Parse(f.ContentType);
                    form.Add(part, field, f.Name);
                }
                req.Content = form;
            }
            else if (sendBody || body.Count > 0)
            {
                req.Content = new StringContent((rawBody ?? body).ToJsonString(), Encoding.UTF8, "application/json");
            }
            HttpResponseMessage res;
            try
            {
                res = await _http.SendAsync(req, ct).ConfigureAwait(false);
            }
            // TaskCanceledException without a cancelled token is HttpClient's timeout.
            catch (Exception e) when (repeatable && i + 1 < attempts
                && (e is HttpRequestException || (e is TaskCanceledException && !ct.IsCancellationRequested)))
            {
                last = e;
                continue;
            }
            using (res)
            {
                var bytes = await res.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
                var status = (int)res.StatusCode;
                // A rate-limited request never ran, so any method may be sent again.
                var wait = res.Headers.RetryAfter?.Delta;
                if (status == 429 && i + 1 < attempts && wait is { } delay && delay <= MaxRetryAfter)
                {
                    last = IrnotiApiException.FromResponse(status, Encoding.UTF8.GetString(bytes));
                    await Task.Delay(delay, ct).ConfigureAwait(false);
                    continue;
                }
                if (status >= 500 && repeatable && i + 1 < attempts)
                {
                    last = IrnotiApiException.FromResponse(status, Encoding.UTF8.GetString(bytes));
                    continue;
                }
                if (status >= 300) throw IrnotiApiException.FromResponse(status, Encoding.UTF8.GetString(bytes));
                return new Reply(res.Content.Headers.ContentType?.ToString() ?? "", bytes);
            }
        }
        throw last ?? new InvalidOperationException("no attempt was made");
    }
}
