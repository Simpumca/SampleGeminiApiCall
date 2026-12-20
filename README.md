# Calling Gemini from ASP.NET Core

A small customer-support Web API (.NET 9, C#) that calls the Google Gemini API over plain HTTP.
Built step by step while learning AI integration in .NET.

**Tutorial:** open [`docs/tutorial.html`](docs/tutorial.html) in a browser for an easy walkthrough with an interactive request-flow diagram.

## What it shows

| Endpoint | What it does |
|---|---|
| `POST /api/ai/ask` | Free-text answer, with a system prompt (role, scope, rules) |
| `POST /api/ai/analyze` | Structured JSON output: category, urgency, sentiment, subscriber ID |
| `POST /api/ai/chat` | Function calling: the model asks, C# runs `get_recharge_status` / `create_callback_request` |

Plus: typed `HttpClient` via `IHttpClientFactory`, retries and timeouts (`Microsoft.Extensions.Http.Resilience`),
a global exception handler that returns clean errors, and config validation at startup.

Subscriber IDs, recharges and tickets are sample data held in memory.

## Run it

1. Get a Gemini API key from Google AI Studio.
2. Save it as a user secret (it never goes in the repo):

   ```
   cd AI.CustomerSupport.API
   dotnet user-secrets set "Gemini:ApiKey" "YOUR_KEY"
   ```

3. Run with the `http` profile (`dotnet run --launch-profile http`, or F5 in Visual Studio).
4. Open `AI.CustomerSupport.API.http` and click **Send request** above any test.

The model name, timeouts and retry count live in `appsettings.json` under `Gemini`.
