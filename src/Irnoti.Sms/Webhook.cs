using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Irnoti.Sms;

/// <summary>A delivery webhook (<c>message.sent</c>, <c>message.delivered</c>, <c>message.failed</c>, …).</summary>
public sealed record WebhookEvent(string Id, string Event, string CreatedAt, JsonNode? Data);

/// <summary>Thrown by <see cref="IrnotiWebhook.Parse(byte[], string, string, int)"/> for a bad signature or body.</summary>
public sealed class WebhookException : Exception
{
    public WebhookException(string message) : base(message) { }
}

public static class IrnotiWebhook
{
    /// <summary>
    /// Checks <c>X-Irnoti-Signature: t=&lt;unix&gt;,v1=&lt;hex&gt;</c>: HMAC-SHA256 of <c>"&lt;t&gt;.&lt;raw body&gt;"</c> with your
    /// <c>whsec_…</c> key. Pass the RAW request body. <paramref name="toleranceSeconds"/> is the accepted clock skew.
    /// </summary>
    public static bool Verify(byte[] rawBody, string? signatureHeader, string secret, int toleranceSeconds = 300)
        => VerifyAt(rawBody, signatureHeader, secret, toleranceSeconds, DateTimeOffset.UtcNow.ToUnixTimeSeconds());

    public static bool Verify(string rawBody, string? signatureHeader, string secret, int toleranceSeconds = 300)
        => Verify(Encoding.UTF8.GetBytes(rawBody), signatureHeader, secret, toleranceSeconds);

    /// <summary>Verify and decode in one step; throws <see cref="WebhookException"/> when refused.</summary>
    public static WebhookEvent Parse(byte[] rawBody, string? signatureHeader, string secret, int toleranceSeconds = 300)
    {
        if (!Verify(rawBody, signatureHeader, secret, toleranceSeconds)) throw new WebhookException("Invalid irnoti webhook signature");
        try
        {
            var o = JsonNode.Parse(rawBody) as JsonObject ?? throw new WebhookException("webhook body is not a JSON object");
            return new WebhookEvent((string?)o["id"] ?? "", (string?)o["event"] ?? "", (string?)o["createdAt"] ?? "", o["data"]?.DeepClone());
        }
        catch (JsonException e)
        {
            throw new WebhookException("webhook body is not valid JSON: " + e.Message);
        }
    }

    public static WebhookEvent Parse(string rawBody, string? signatureHeader, string secret, int toleranceSeconds = 300)
        => Parse(Encoding.UTF8.GetBytes(rawBody), signatureHeader, secret, toleranceSeconds);

    internal static bool VerifyAt(byte[] rawBody, string? header, string secret, int tolerance, long now)
    {
        if (string.IsNullOrEmpty(header)) return false;
        long? t = null;
        string? v1 = null;
        foreach (var part in header.Split(','))
        {
            var eq = part.IndexOf('=');
            if (eq < 0) return false;
            var key = part[..eq];
            var val = part[(eq + 1)..];
            if (key == "t") { if (long.TryParse(val, out var n)) t = n; }
            else if (key == "v1") v1 = val;
            else return false;
        }
        if (t is null || v1 is null || v1.Length != 64 || Math.Abs(now - t.Value) > tolerance) return false;
        byte[] sig;
        try { sig = Convert.FromHexString(v1); } catch (FormatException) { return false; }
        using var mac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var prefix = Encoding.UTF8.GetBytes(t.Value + ".");
        var msg = new byte[prefix.Length + rawBody.Length];
        prefix.CopyTo(msg, 0);
        rawBody.CopyTo(msg, prefix.Length);
        return CryptographicOperations.FixedTimeEquals(mac.ComputeHash(msg), sig);
    }
}
