# Quickstart (.NET)

Goal: send your first SMS with the irnoti .NET SDK in about 5 minutes, without spending money.

Full call list: [docs/API.md](docs/API.md). Full API reference (the docs panel): [irnoti.com/docs](https://irnoti.com/docs).

## 1. Install

```bash
dotnet new console -n Hello && cd Hello
dotnet add package Irnoti.Sms
```

Requires .NET 8 or newer.

## 2. Get an access key

In the irnoti panel create an **access key** (docs panel → *Authentication / Access keys*).

- `irn_test_…`: sandbox key. Nothing is sent, nothing is charged. **Start with this.**
- `irn_live_…`: real key. Sends real SMS and charges your wallet.

Keep it in an environment variable, never in source control or client-side code:

```bash
export IRNOTI_API_KEY=irn_test_xxxxxxxx
```

## 3. Send a test SMS (sandbox, free)

```csharp
using Irnoti.Sms;

using var irnoti = new IrnotiClient(Environment.GetEnvironmentVariable("IRNOTI_API_KEY") ?? throw new Exception("set IRNOTI_API_KEY"));

// How much would it cost? (no send, no charge)
Console.WriteLine(await irnoti.Sms.QuoteAsync(new { lineId = "sandbox", to = "09121234567", text = "Hello" }));

// Send. idempotencyKey makes retries safe: the same key never sends twice.
try
{
    Console.WriteLine(await irnoti.Sms.SendAsync(new { lineId = "sandbox", to = "09121234567", text = "Hello", idempotencyKey = "my-first-send" }));
    // {"batchId":"…","count":1,"totalPrice":"…","replayed":false}
}
catch (IrnotiApiException e)
{
    Console.Error.WriteLine($"{e.Status} {e.Code} {e.Message}");
}
```

`totalPrice` is an integer amount in **Rial, returned as a string**: don't convert it to a float.

## 4. Go live

1. Switch to an `irn_live_…` key and drop `lineId: "sandbox"` (the server picks your default line, or pass a real line id).
2. Top up your wallet in the panel; sends fail with an *insufficient balance* error when it is empty.

3. Set up a webhook to receive delivery reports (`message.sent`, `message.delivered`, `message.failed`) and verify its signature with the SDK helper.

## Next

- Every other service (email, OTP verification, push, voice, AI, phonebook, VoIP, …) is on the same client: see [docs/API.md](docs/API.md).
- Other languages: [Node.js](https://github.com/irnoti/node-sdk) · [Python](https://github.com/irnoti/python-sdk) · [PHP](https://github.com/irnoti/php-sdk) · [Laravel](https://github.com/irnoti/laravel-sdk) · [Go](https://github.com/irnoti/go-sdk) · [.NET](https://github.com/irnoti/dotnet-sdk) · [Rust](https://github.com/irnoti/rust-sdk).
