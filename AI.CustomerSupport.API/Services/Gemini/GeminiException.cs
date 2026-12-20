namespace AI.CustomerSupport.API.Services.Gemini;

// Step 6: thrown when Gemini fails. StatusCode = what Gemini returned (429, 503, 404...),
// or 502 when Gemini answered but the answer was unusable (empty, invalid JSON, endless tool calls).
// AIExceptionHandler turns this into a clean message for the customer.
public class GeminiException : Exception
{
    public int StatusCode { get; }

    public GeminiException(int statusCode, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
    }
}
