using AI.CustomerSupport.API.Models;

namespace AI.CustomerSupport.API.Services;

// The contract. Controller depends on THIS, not on Gemini.
// Tomorrow you can write OpenAIService : IAIService and the controller does not change.
public interface IAIService
{
    // Step 2-3: free-text answer
    Task<AIResponse> AskAsync(string question, bool useSystemPrompt = true, CancellationToken cancellationToken = default);

    // Step 4: structured JSON answer, already converted to a C# object
    Task<SupportTicketAnalysis> AnalyzeAsync(string customerMessage, CancellationToken cancellationToken = default);

    // Step 5: the model can ask us to run C# functions (function calling)
    Task<AgentResponse> ChatWithToolsAsync(string customerMessage, CancellationToken cancellationToken = default);
}