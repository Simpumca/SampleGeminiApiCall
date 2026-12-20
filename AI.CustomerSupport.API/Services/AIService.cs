using System.Net.Http.Json;
using System.Text.Json;
using AI.CustomerSupport.API.Models;
using AI.CustomerSupport.API.Prompts;
using AI.CustomerSupport.API.Services.Gemini;
using AI.CustomerSupport.API.Services.Tools;
using Microsoft.Extensions.Options;

namespace AI.CustomerSupport.API.Services;

public class AIService : IAIService
{
    // Web defaults = camelCase + case-insensitive, same as ASP.NET Core uses for controllers.
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    // Step 5 safety limit: stop if the model keeps asking for functions forever
    private const int MaxGeminiCalls = 5;

    private readonly HttpClient _httpClient;      // created by IHttpClientFactory (see Program.cs)
    private readonly GeminiOptions _options;
    private readonly ILogger<AIService> _logger;
    private readonly SupportTools _tools;         // Step 5: the C# functions the model may ask for

    public AIService(HttpClient httpClient, IOptions<GeminiOptions> options, ILogger<AIService> logger, SupportTools tools)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
        _tools = tools;
    }

    // ---------- Step 2-3: free text ----------
    public async Task<AIResponse> AskAsync(string question, bool useSystemPrompt = true, CancellationToken cancellationToken = default)
    {
        // systemInstruction = rules from US (fixed), contents = question from the CUSTOMER (untrusted)
        var geminiRequest = new GeminiRequest(
            Contents: [UserMessage(question)],
            SystemInstruction: useSystemPrompt ? SystemInstruction(SystemPrompts.CustomerSupport) : null);

        var result = await SendAsync(geminiRequest, cancellationToken);

        return new AIResponse
        {
            Answer = result.Text,
            Model = result.Model,
            InputTokens = result.Usage?.PromptTokenCount ?? 0,
            OutputTokens = result.Usage?.CandidatesTokenCount ?? 0,
            ThinkingTokens = result.Usage?.ThoughtsTokenCount ?? 0,
            TotalTokens = result.Usage?.TotalTokenCount ?? 0
        };
    }

    // ---------- Step 4: structured JSON ----------
    public async Task<SupportTicketAnalysis> AnalyzeAsync(string customerMessage, CancellationToken cancellationToken = default)
    {
        var geminiRequest = new GeminiRequest(
            Contents: [UserMessage(customerMessage)],
            SystemInstruction: SystemInstruction(SystemPrompts.CustomerSupport),
            GenerationConfig: new GeminiGenerationConfig(
                ResponseMimeType: "application/json",                  // "reply with JSON only"
                ResponseSchema: ResponseSchemas.SupportTicketAnalysis)); // "...in exactly this shape"

        var result = await SendAsync(geminiRequest, cancellationToken);

        // The answer text IS a JSON string, e.g. {"category":"Recharge","urgency":"High",...}
        // Still validate: a cut-off answer (finishReason=MAX_TOKENS) or a bad enum value would break here.
        try
        {
            return JsonSerializer.Deserialize<SupportTicketAnalysis>(result.Text, JsonOptions)
                ?? throw new JsonException("Model returned null");
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Model returned invalid JSON (finish={FinishReason}): {Text}", result.FinishReason, result.Text);
            throw new GeminiException(StatusCodes.Status502BadGateway, "AI returned invalid JSON", ex);
        }
    }

    // ---------- Step 5: function calling ----------
    public async Task<AgentResponse> ChatWithToolsAsync(string customerMessage, CancellationToken cancellationToken = default)
    {
        // The whole conversation so far. It GROWS every round and is sent in full every time,
        // because Gemini remembers nothing between HTTP calls.
        var conversation = new List<GeminiContent> { UserMessage(customerMessage) };
        var response = new AgentResponse();

        for (var call = 1; call <= MaxGeminiCalls; call++)
        {
            // 1. Send conversation + the menu of functions
            var geminiRequest = new GeminiRequest(
                Contents: conversation,
                SystemInstruction: SystemInstruction(SystemPrompts.CustomerSupportWithTools),
                Tools: [SupportTools.Declarations]);

            var result = await SendAsync(geminiRequest, cancellationToken);
            response.GeminiCalls = call;
            response.TotalTokens += result.Usage?.TotalTokenCount ?? 0;

            // 2. Did the model ask for any function?
            var functionCalls = result.Content?.Parts
                .Where(p => p.FunctionCall is not null)
                .Select(p => p.FunctionCall!)
                .ToList() ?? [];

            // 3. No -> this is the final answer. Done.
            if (functionCalls.Count == 0)
            {
                response.Answer = result.Text;
                return response;
            }

            // 4. Yes -> add the model's turn to the conversation EXACTLY as received
            //    (it contains the functionCall and the thoughtSignature Gemini needs back)
            conversation.Add(result.Content!);

            // 5. Run each requested function in C#, collect the results
            var functionResults = new List<GeminiPart>();
            foreach (var functionCall in functionCalls)
            {
                var output = _tools.Execute(functionCall);

                response.ToolCalls.Add(new ToolCallLog
                {
                    Name = functionCall.Name,
                    Arguments = functionCall.Args?.GetRawText() ?? "{}",
                    Result = output
                });

                functionResults.Add(new GeminiPart(
                    FunctionResponse: new GeminiFunctionResponse(functionCall.Name, output, functionCall.Id)));
            }

            // 6. Add the results to the conversation as a "user" turn, then loop: Gemini writes the answer
            conversation.Add(new GeminiContent("user", functionResults));
        }

        throw new GeminiException(StatusCodes.Status502BadGateway, $"Model still asking for functions after {MaxGeminiCalls} calls");
    }

    // ---------- Shared: one HTTP call to Gemini ----------
    private async Task<GeminiResult> SendAsync(GeminiRequest geminiRequest, CancellationToken cancellationToken)
    {
        // POST to  {BaseUrl}models/{Model}:generateContent   (API key header set in Program.cs)
        var url = $"models/{_options.Model}:generateContent";
        using var httpResponse = await _httpClient.PostAsJsonAsync(url, geminiRequest, cancellationToken);

        // Non-200 = log Gemini's error body, then fail
        if (!httpResponse.IsSuccessStatusCode)
        {
            var errorBody = await httpResponse.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError("Gemini returned {StatusCode}: {ErrorBody}", (int)httpResponse.StatusCode, errorBody);
            throw new GeminiException((int)httpResponse.StatusCode, $"Gemini call failed with status {(int)httpResponse.StatusCode}");
        }

        var geminiResponse = await httpResponse.Content.ReadFromJsonAsync<GeminiResponse>(cancellationToken)
            ?? throw new GeminiException(StatusCodes.Status502BadGateway, "Gemini returned an empty response");

        // Answer text lives at candidates[0].content.parts[*].text
        var firstCandidate = geminiResponse.Candidates?.FirstOrDefault();
        var text = string.Concat(firstCandidate?.Content?.Parts.Select(p => p.Text) ?? []);
        var usage = geminiResponse.UsageMetadata;
        var model = geminiResponse.ModelVersion ?? _options.Model;

        _logger.LogInformation(
            "Gemini {Model} json={IsJson} tools={HasTools} finish={FinishReason} tokens: in={In} out={Out} thinking={Thinking} total={Total}",
            model, geminiRequest.GenerationConfig?.ResponseMimeType == "application/json", geminiRequest.Tools is not null,
            firstCandidate?.FinishReason,
            usage?.PromptTokenCount, usage?.CandidatesTokenCount, usage?.ThoughtsTokenCount, usage?.TotalTokenCount);

        return new GeminiResult(text, firstCandidate?.FinishReason, model, usage, firstCandidate?.Content);
    }

    private static GeminiContent UserMessage(string text) => new("user", [new GeminiPart(Text: text)]);

    private static GeminiContent SystemInstruction(string text) => new(null, [new GeminiPart(Text: text)]);

    // Content = the model's full turn (text and/or functionCall parts). Step 5 needs it.
    private record GeminiResult(string Text, string? FinishReason, string Model, GeminiUsage? Usage, GeminiContent? Content);
}