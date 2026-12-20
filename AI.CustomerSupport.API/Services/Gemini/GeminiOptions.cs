namespace AI.CustomerSupport.API.Services.Gemini;

// Bound from the "Gemini" section of configuration.
// ApiKey comes from user-secrets ("Gemini:ApiKey"), the rest from appsettings.json.
public class GeminiOptions
{
    public const string SectionName = "Gemini";

    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;

    // Step 6: resilience settings
    public int AttemptTimeoutSeconds { get; set; } = 30;   // max time for ONE try
    public int TotalTimeoutSeconds { get; set; } = 90;     // max time for ALL tries together
    public int MaxRetries { get; set; } = 3;               // extra tries after the first one fails
}
