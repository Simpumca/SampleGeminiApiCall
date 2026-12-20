using AI.CustomerSupport.API.Infrastructure;
using AI.CustomerSupport.API.Services;
using AI.CustomerSupport.API.Services.Gemini;
using AI.CustomerSupport.API.Services.Tools;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// 1. Bind "Gemini" config section (appsettings.json + user-secrets) to GeminiOptions
//    Step 6: and CHECK it when the app starts. Bad config = app refuses to start, with a clear message,
//    instead of failing later on the first customer request.
builder.Services.AddOptions<GeminiOptions>()
    .Bind(builder.Configuration.GetSection(GeminiOptions.SectionName))
    .Validate(o => !string.IsNullOrWhiteSpace(o.ApiKey),
        "Gemini:ApiKey missing. Run: dotnet user-secrets set \"Gemini:ApiKey\" \"<key>\"")
    .Validate(o => !string.IsNullOrWhiteSpace(o.Model),
        "Gemini:Model missing in appsettings.json")
    .Validate(o => Uri.IsWellFormedUriString(o.BaseUrl, UriKind.Absolute) && o.BaseUrl.EndsWith('/'),
        "Gemini:BaseUrl must be a full URL ending with '/'")
    .ValidateOnStart();

// Step 5: our C# functions. Singleton = ONE instance for the whole app (keeps the fake ticket list).
builder.Services.AddSingleton<SupportTools>();

// Step 6: read the timeout/retry numbers once, for the resilience handler below
var geminiSettings = builder.Configuration.GetSection(GeminiOptions.SectionName).Get<GeminiOptions>() ?? new GeminiOptions();

// 2. Typed HttpClient: IHttpClientFactory creates the HttpClient and injects it into AIService.
//    Whoever asks for IAIService gets AIService.
builder.Services.AddHttpClient<IAIService, AIService>((serviceProvider, client) =>
{
    var gemini = serviceProvider.GetRequiredService<IOptions<GeminiOptions>>().Value;

    client.BaseAddress = new Uri(gemini.BaseUrl);
    client.DefaultRequestHeaders.Add("x-goog-api-key", gemini.ApiKey);
    client.Timeout = Timeout.InfiniteTimeSpan;   // Step 6: timeouts are handled by the resilience handler below
})
// Step 6: retry + timeouts + circuit breaker, in one line (Microsoft.Extensions.Http.Resilience / Polly).
// Retries automatically on: 408, 429, 5xx, network errors and attempt timeouts. NOT on 400/401/403/404.
.AddStandardResilienceHandler(options =>
{
    options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(geminiSettings.AttemptTimeoutSeconds);
    options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(geminiSettings.TotalTimeoutSeconds);
    options.Retry.MaxRetryAttempts = geminiSettings.MaxRetries;
    options.Retry.Delay = TimeSpan.FromSeconds(2);   // waits ~2s, ~4s, ~8s between tries (+ a little randomness)
    // Rule of the library: circuit breaker sampling window must be at least 2x the attempt timeout
    options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(geminiSettings.AttemptTimeoutSeconds * 2);
});

// Step 6: global error handling -> clean JSON errors (ProblemDetails) instead of stack traces
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<AIExceptionHandler>();

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();   // Step 6: must be first, so it catches errors from everything after it

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
