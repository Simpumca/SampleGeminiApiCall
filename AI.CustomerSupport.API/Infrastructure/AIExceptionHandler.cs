using AI.CustomerSupport.API.Services.Gemini;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace AI.CustomerSupport.API.Infrastructure;

// Step 6: ONE place that catches every unhandled exception.
// - Full details (stack trace, Gemini's error body) go to the LOG, for us.
// - A short, safe message goes to the CUSTOMER. Never leak stack traces, quotas or keys.
public class AIExceptionHandler : IExceptionHandler
{
    private const string Busy = "The assistant is busy right now. Please try again in a minute.";
    private const string Unavailable = "The assistant is temporarily unavailable. Please try again shortly.";
    private const string TooSlow = "The assistant took too long to answer. Please try again.";
    private const string ConfigError = "The assistant is not available right now. Our team has been notified.";
    private const string Generic = "Something went wrong. Please try again.";

    private readonly ILogger<AIExceptionHandler> _logger;
    private readonly IProblemDetailsService _problemDetailsService;

    public AIExceptionHandler(ILogger<AIExceptionHandler> logger, IProblemDetailsService problemDetailsService)
    {
        _logger = logger;
        _problemDetailsService = problemDetailsService;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // Customer closed the browser / cancelled: nobody is waiting for an answer
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            _logger.LogInformation("Client cancelled the request");
            httpContext.Response.StatusCode = 499;
            return true;
        }

        // Pick HTTP status + customer message. The FIRST matching line wins.
        var (statusCode, message) = exception switch
        {
            GeminiException { StatusCode: 429 } => (StatusCodes.Status503ServiceUnavailable, Busy),          // quota / rate limit
            GeminiException { StatusCode: >= 400 and < 500 } => (StatusCodes.Status502BadGateway, ConfigError), // our bug: bad key, model, request
            GeminiException => (StatusCodes.Status503ServiceUnavailable, Unavailable),                      // Gemini 5xx or unusable answer
            BrokenCircuitException => (StatusCodes.Status503ServiceUnavailable, Unavailable),               // too many failures, pausing calls
            TimeoutRejectedException => (StatusCodes.Status504GatewayTimeout, TooSlow),                     // our timeout fired
            _ => (StatusCodes.Status500InternalServerError, Generic)
        };

        _logger.LogError(exception, "Request failed -> returning {StatusCode} to client", statusCode);

        httpContext.Response.StatusCode = statusCode;
        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails { Status = statusCode, Title = message }
        });
    }
}
