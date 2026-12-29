# Irnoti.Sms

[![NuGet](https://img.shields.io/nuget/v/Irnoti.Sms.svg)](https://www.nuget.org/packages/Irnoti.Sms) [![tests](https://github.com/irnoti/dotnet-sms-panel-api/actions/workflows/tests.yml/badge.svg)](https://github.com/irnoti/dotnet-sms-panel-api/actions/workflows/tests.yml) [![license](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE.md)

.NET SDK for the irnoti API (SMS panel services). `HttpClient` + `System.Text.Json`, async everywhere, net8.0+.

```bash
dotnet add package Irnoti.Sms
```

```csharp
using System.Text.Json.Nodes;
using Irnoti.Sms;

using var irnoti = new IrnotiClient(Environment.GetEnvironmentVariable("IRNOTI_API_KEY")!); // new IrnotiClient(key, new IrnotiOptions { BaseUrl = .., Timeout = .., Retries = .., HttpClient = .. })

var quote = await irnoti.Sms.QuoteAsync(new { to = "09121234567", text = "Hi" });                                  // exact price, no send
try
{
    var sent = await irnoti.Sms.SendAsync(new { to = "09121234567", text = "Hi", idempotencyKey = "order-42" }); // single / bulk / group / scheduled
    await irnoti.Sms.PatternAsync(new { code = "k3f9a2", to = "09121234567", @params = new { code = "4821" } }); // approved OTP template
}
catch (IrnotiApiException e) when (e.IsInsufficientBalance)
{
    Console.WriteLine("top up");
}
```

Arguments are an anonymous object, a dictionary or a `JsonObject` with the API's field names (`lineId`, `scheduledAt`, …); path ids come first (`irnoti.Sms.GetMessageAsync("918")`); uploads take a `FileUpload`. Results are `JsonNode?` (`(string?)res["batchId"]`); binary answers (`Tts.SayPostAsync`, `Video.FileAsync`) are `byte[]`. A call the SDK does not wrap yet: `irnoti.RequestAsync("POST", "/path", null, body)`. Multi-tenant: `irnoti.WithApiKey(customerKey)`.

Webhooks: `IrnotiWebhook.Parse(rawBody, signatureHeader, secret)` (throws `WebhookException`).

## Quickstart

New here? Follow **[QUICKSTART.md](QUICKSTART.md)**: install, get a key, send your first (free, sandbox) SMS in 5 minutes.

## What can this SDK do?

One client covers the whole irnoti API: **95 operations in 11 resources**. Each resource below maps to a section of the API docs at [irnoti.com/docs](https://irnoti.com/docs).

| Resource | Calls | Examples |
|---|---|---|
| `irnoti.Sms` | 12 | `sos`, `send`, `quote`, `pattern`, … |
| `irnoti.Phonebook` | 16 | `listGroups`, `createGroup`, `addContacts`, `getGroup`, … |
| `irnoti.Broker` | 13 | `list`, `get`, `create`, `rename`, … |
| `irnoti.Wallet` | 2 | `get`, `transactions` |
| `irnoti.Verify` | 9 | `info`, `create`, `list`, `get`, … |
| `irnoti.Services` | 13 | `availability`, `prices`, `intlRates`, `voicefiles`, … |
| `irnoti.Voip` | 5 | `price`, `call`, `calls`, `otp`, … |
| `irnoti.LinkTracker` | 5 | `send`, `holdouts`, `holdoutNow`, `campaigns`, … |
| `irnoti.NumberBanks` | 4 | `list`, `facets`, `quote`, `send` |
| `irnoti.ProjectSms` | 5 | `send`, `pattern`, `quote`, `messages`, … |
| `irnoti.Bots` | 11 | `info`, `list`, `get`, `customers`, … |

The complete list (every call with its HTTP route, scope and sandbox support) is in **[docs/API.md](docs/API.md)**. Every call is a thin wrapper over one HTTP endpoint and returns the API's JSON.

> Typical flow: list your lines → `sms.quote` → `sms.send` (with an `idempotencyKey`) → read the message or receive the webhook. Use an `irn_test_…` key and line `sandbox` while experimenting: nothing is sent or charged.

## Behaviour shared by all irnoti SDKs

- **Auth:** `Authorization: Bearer irn_live_…`. Use an `irn_test_…` key (with `lineId: "sandbox"` for SMS) to try the API for free. Keys carry scopes (`sms.send`, `sms.read`, `wallet.read`, `phonebook.read|write`, `bot.send|read`, `broker.read|write|request`, `verify.send|read`, `email.send|read|manage`, `tts.say`, `ai.*`, `video.create|read`, …); a missing scope is a `403`.
- **Money** is integer **Rial** returned as a **string** (`"1960"`): never parse it into a float.
- **Idempotency:** sends take an `idempotencyKey`; retrying with the same key never sends twice (`replayed: true`). Automatic retry rules: [docs/RELIABILITY.md](docs/RELIABILITY.md).
- **Errors:** one error type carrying the HTTP `status`, the API's machine `code` (`insufficient_balance`, `invalid_recipients`, `no_price`, … — empty for plain 401/403/404) and `details`, with helpers such as "insufficient balance", "rate limited" and "unauthenticated".
- **Limits:** SMS send 600 req/min, pattern 1200 req/min per IP (`429` when exceeded); other services have their own limits. See [docs/RELIABILITY.md](docs/RELIABILITY.md).
- **Webhooks:** verify the **raw** body against `X-Irnoti-Signature: t=<unix>,v1=<hex>` (HMAC-SHA256 of `"<t>.<body>"` with your `whsec_…` key); signatures older than 5 minutes are rejected.
- **Files and binary answers:** upload endpoints (phonebook CSV, email contacts) take a file; endpoints that answer with CSV, audio or video return text or bytes instead of JSON.
- Bot-builder creation/configuration and verify settings are panel-only; Telegram broker bots can be managed through the API.

## Reliability and API guarantees

| Question | Today |
|---|---|
| Stable API versioning? | `/v1`. Breaking changes get at least 6 months' notice, with `Deprecation` and `Sunset` headers. |
| Automated API contract tests? | Yes on the platform: routes, request schemas and the answers of the main endpoints. |
| Are breaking changes managed? | Yes: 6 months' notice. Pin the SDK version. |
| Same retry policy everywhere? | One rule for the server SDKs; mobile SDKs and webhooks have their own. This SDK retries once: safe calls, and a short `429`. |
| Rate limits per account, key, IP, service? | By client IP and endpoint, plus an optional daily quota per account. **Not** per access key. |
| Webhook retry and replay? | Retry: yes, 6 attempts over about 8.5 hours. Replay: yes, from the panel. |
| Published SLA / response time? | No. Live status: [irnoti.com/server-status](https://irnoti.com/server-status). |

Details: **[docs/RELIABILITY.md](docs/RELIABILITY.md)**.

Sibling SDKs: [Node.js](https://github.com/irnoti/node-sdk) · [Python](https://github.com/irnoti/python-sdk) · [PHP](https://github.com/irnoti/php-sdk) · [Laravel](https://github.com/irnoti/laravel-sdk) · [Go](https://github.com/irnoti/go-sdk) · [.NET](https://github.com/irnoti/dotnet-sdk) · [Rust](https://github.com/irnoti/rust-sdk). API reference: [irnoti.com/docs](https://irnoti.com/docs).

MIT licensed.
