using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Irnoti.Sms.Tests;

public sealed record Seen(string Method, string PathAndQuery, Dictionary<string, string> Headers, string Body, string? ContentType);

public sealed class FakeHandler : HttpMessageHandler
{
    public List<Seen> Requests { get; } = new();
    public int? RetryAfterSeconds { get; set; }
    public Func<int, (int Status, string Body, string ContentType, byte[]? Bytes)> Reply { get; set; } = _ => (200, "{}", "application/json", null);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var body = request.Content is null ? "" : Encoding.UTF8.GetString(await request.Content.ReadAsByteArrayAsync(ct));
        var headers = request.Headers.ToDictionary(h => h.Key.ToLowerInvariant(), h => string.Join(",", h.Value));
        Requests.Add(new Seen(request.Method.Method, request.RequestUri!.PathAndQuery, headers, body, request.Content?.Headers.ContentType?.MediaType));
        var (status, text, ct2, bytes) = Reply(Requests.Count);
        var res = new HttpResponseMessage((HttpStatusCode)status) { Content = bytes is null ? new StringContent(text, Encoding.UTF8, ct2) : new ByteArrayContent(bytes) };
        if (status == 429 && RetryAfterSeconds is { } s) res.Headers.RetryAfter = new(TimeSpan.FromSeconds(s));
        if (bytes is not null) res.Content.Headers.ContentType = new("application/octet-stream") { MediaType = ct2 };
        return res;
    }
}

public class SdkTests
{
    private static (IrnotiClient, FakeHandler) Make(int retries = 1)
    {
        var h = new FakeHandler();
        return (new IrnotiClient("irn_test_k", new IrnotiOptions { HttpClient = new HttpClient(h), Retries = retries }), h);
    }

    [Fact]
    public async Task ShortRateLimitIsWaitedOutEvenWithoutAKey()
    {
        var (c, h) = Make();
        h.RetryAfterSeconds = 0;
        h.Reply = n => n == 1 ? (429, "{}", "application/json", null) : (200, "{\"batchId\":\"9\"}", "application/json", null);
        await c.Sms.SendAsync(new { to = "0912", text = "x" });
        Assert.Equal(2, h.Requests.Count);
    }

    [Fact]
    public async Task LongRateLimitIsReturnedAtOnce()
    {
        var (c, h) = Make();
        h.RetryAfterSeconds = 3600;
        h.Reply = _ => (429, "{}", "application/json", null);
        await Assert.ThrowsAsync<IrnotiApiException>(() => c.Sms.SendAsync(new { to = "0912", text = "x", idempotencyKey = "k1" }));
        Assert.Single(h.Requests);
    }

    [Fact]
    public async Task SendBuildsTheRequest()
    {
        var (c, h) = Make();
        h.Reply = _ => (200, "{\"batchId\":\"1\",\"totalPrice\":\"1960\"}", "application/json", null);
        var res = await c.Sms.SendAsync(new { to = "0912", text = "Hi", idempotencyKey = "k1" });
        Assert.Equal("1960", (string?)res!["totalPrice"]);
        var seen = h.Requests.Single();
        Assert.Equal(("POST", "/v1/sms/send"), (seen.Method, seen.PathAndQuery));
        Assert.Equal("Bearer irn_test_k", seen.Headers["authorization"]);
        Assert.Equal("k1", seen.Headers["idempotency-key"]);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(seen.Body), JsonNode.Parse("{\"to\":\"0912\",\"text\":\"Hi\"}")));
    }

    [Fact]
    public async Task GetParamsGoToTheQueryAndPathIsEncoded()
    {
        var (c, h) = Make();
        await c.Sms.ListMessagesAsync(new { take = 5, before = "a b" });
        await c.Sms.GetMessageAsync("x/y");
        Assert.Contains("take=5", h.Requests[0].PathAndQuery);
        Assert.Contains("before=a%20b", h.Requests[0].PathAndQuery);
        Assert.Equal("/v1/sms/messages/x%2Fy", h.Requests[1].PathAndQuery);
    }

    [Fact]
    public async Task IdempotencyKeyMakesASendRetryable()
    {
        var (c, h) = Make();
        h.Reply = n => n == 1 ? (503, "{\"message\":\"boom\"}", "application/json", null) : (200, "{\"batchId\":\"9\"}", "application/json", null);
        var res = await c.Sms.SendAsync(new { to = "0912", text = "x", idempotencyKey = "k1" });
        Assert.Equal("9", (string?)res!["batchId"]);
        Assert.Equal(2, h.Requests.Count);
    }

    [Fact]
    public async Task SendsWithoutAKeyAreNeverRetried()
    {
        var (c, h) = Make();
        h.Reply = _ => (503, "{\"message\":\"boom\"}", "application/json", null);
        var e = await Assert.ThrowsAsync<IrnotiApiException>(() => c.Sms.SendAsync(new { to = "0912", text = "x" }));
        Assert.True(e.IsServerError);
        Assert.Single(h.Requests);
    }

    [Fact]
    public async Task GetRetriesOnServerErrors()
    {
        var (c, h) = Make();
        h.Reply = n => n == 1 ? (502, "{}", "application/json", null) : (200, "{\"balance\":\"5\"}", "application/json", null);
        Assert.Equal("5", (string?)(await c.Wallet.GetAsync())!["balance"]);
        Assert.Equal(2, h.Requests.Count);
    }

    [Fact]
    public async Task ErrorMapping()
    {
        var (c, h) = Make();
        h.Reply = n => n == 1
            ? (422, "{\"code\":\"invalid_recipients\",\"message\":[\"bad number\"],\"details\":[\"0912\"]}", "application/json", null)
            : (402, "", "application/json", null);
        var e = await Assert.ThrowsAsync<IrnotiApiException>(() => c.Sms.SendAsync(new { to = "0912", text = "x" }));
        Assert.Equal((422, "invalid_recipients", "irnoti: bad number (HTTP 422, invalid_recipients)"), (e.Status, e.Code, e.Message));
        Assert.True(e.IsValidationError && e.IsInvalidRecipients);
        Assert.Equal("0912", (string?)e.Details![0]);
        var e2 = await Assert.ThrowsAsync<IrnotiApiException>(() => c.Sms.SendAsync(new { to = "1", text = "x" }));
        Assert.True(e2.IsInsufficientBalance);
    }

    [Fact]
    public async Task MultipartUpload()
    {
        var (c, h) = Make();
        await c.Phonebook.ImportContactsAsync("12", new FileUpload("c.csv", "0912,Ali", "text/csv"));
        var seen = h.Requests.Single();
        Assert.Equal("multipart/form-data", seen.ContentType);
        Assert.Contains("filename=c.csv", seen.Body);
        Assert.Contains("0912,Ali", seen.Body);
    }

    [Fact]
    public async Task WithApiKeyAndRawRequest()
    {
        var (c, h) = Make();
        h.Reply = _ => (200, "{\"ok\":true}", "application/json", null);
        var other = c.WithApiKey("irn_live_other");
        var res = await other.RequestAsync("post", "/future/thing", null, new JsonObject { ["a"] = 1 });
        Assert.True((bool?)res!["ok"]);
        var seen = h.Requests.Single();
        Assert.Equal("Bearer irn_live_other", seen.Headers["authorization"]);
        Assert.Equal(("POST", "/v1/future/thing"), (seen.Method, seen.PathAndQuery));
    }

    [Fact]
    public void ApiKeyIsRequired() => Assert.Throws<ArgumentException>(() => new IrnotiClient(""));

    private const string Body = "{\"id\":\"e1\",\"event\":\"message.delivered\",\"createdAt\":\"now\",\"data\":{}}";

    private static string Sign(long t, string secret)
    {
        using var mac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return $"t={t},v1={Convert.ToHexString(mac.ComputeHash(Encoding.UTF8.GetBytes(t + "." + Body))).ToLowerInvariant()}";
    }

    [Fact]
    public void WebhookVerification()
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        Assert.True(IrnotiWebhook.Verify(Body, Sign(now, "whsec_test"), "whsec_test"));
        Assert.False(IrnotiWebhook.Verify("{}", Sign(now, "whsec_test"), "whsec_test"));
        Assert.False(IrnotiWebhook.Verify(Body, Sign(1, "whsec_test"), "whsec_test"));
        Assert.False(IrnotiWebhook.Verify(Body, Sign(now, "other"), "whsec_test"));
        Assert.False(IrnotiWebhook.Verify(Body, "garbage", "whsec_test"));
        Assert.False(IrnotiWebhook.Verify(Body, null, "whsec_test"));
        Assert.Equal("message.delivered", IrnotiWebhook.Parse(Body, Sign(now, "whsec_test"), "whsec_test").Event);
        Assert.Throws<WebhookException>(() => IrnotiWebhook.Parse(Body, "garbage", "whsec_test"));
    }
}
