using System;
using System.Linq;
using System.Text.Json.Nodes;

namespace Irnoti.Sms;

/// <summary>A non-2xx answer from the API. <see cref="Code"/> is the machine-readable code (empty for plain 401/403/404 answers).</summary>
public sealed class IrnotiApiException : Exception
{
    public int Status { get; }
    public string Code { get; }
    /// <summary>Invalid numbers, missing template params or per-field validation errors.</summary>
    public JsonNode? Details { get; }

    public IrnotiApiException(int status, string code, string message, JsonNode? details)
        : base(string.IsNullOrEmpty(code) ? $"irnoti: {message} (HTTP {status})" : $"irnoti: {message} (HTTP {status}, {code})")
    {
        Status = status;
        Code = code;
        Details = details;
    }

    internal static IrnotiApiException FromResponse(int status, string raw)
    {
        JsonObject? body = null;
        try { body = JsonNode.Parse(raw) as JsonObject; } catch (System.Text.Json.JsonException) { }
        string message = $"irnoti API error (HTTP {status})";
        if (body?["message"] is JsonValue v && v.TryGetValue<string>(out var s) && s.Length > 0) message = s;
        else if (body?["message"] is JsonArray a) message = string.Join(" ", a.Select(x => x is JsonValue jv && jv.TryGetValue<string>(out var t) ? t : x?.ToJsonString() ?? ""));
        var code = body?["code"] is JsonValue c && c.TryGetValue<string>(out var cs) ? cs : "";
        return new IrnotiApiException(status, code, message, body?["details"]?.DeepClone());
    }

    public bool IsValidationError => Code is "validation_error" or "invalid_recipients" or "missing_params";
    public bool IsInvalidRecipients => Code == "invalid_recipients";
    public bool IsInsufficientBalance => Status == 402 || Code == "insufficient_balance";
    public bool IsNoPrice => Code == "no_price";
    public bool IsRateLimited => Status == 429;
    public bool IsUnauthenticated => Status == 401;
    public bool IsForbidden => Status == 403;
    public bool IsNotFound => Status == 404;
    public bool IsConflict => Status == 409;
    public bool IsServerError => Status >= 500;
}
