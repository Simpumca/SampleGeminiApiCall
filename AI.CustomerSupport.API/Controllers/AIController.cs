using AI.CustomerSupport.API.Models;
using AI.CustomerSupport.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace AI.CustomerSupport.API.Controllers;

[ApiController]
[Route("api/[controller]")]   // => /api/ai
public class AIController : ControllerBase
{
    private readonly IAIService _aiService;

    public AIController(IAIService aiService)
    {
        _aiService = aiService;
    }

    // POST /api/ai/ask   body: { "question": "What is RAG?" }
    [HttpPost("ask")]
    public async Task<ActionResult<AIResponse>> Ask([FromBody] AIRequest request, CancellationToken cancellationToken)
    {
        var response = await _aiService.AskAsync(request.Question, request.UseSystemPrompt, cancellationToken);
        return Ok(response);
    }

    // POST /api/ai/analyze   body: { "question": "Mera recharge fail ho gaya, paise kat gaye!" }
    // Step 4: returns structured JSON (category, urgency, sentiment, ...) instead of free text
    [HttpPost("analyze")]
    public async Task<ActionResult<SupportTicketAnalysis>> Analyze([FromBody] AIRequest request, CancellationToken cancellationToken)
    {
        var analysis = await _aiService.AnalyzeAsync(request.Question, cancellationToken);
        return Ok(analysis);
    }

    // POST /api/ai/chat   body: { "question": "Mera recharge status batao, ID 02512345678" }
    // Step 5: the model can ask our C# code to run functions (get_recharge_status, create_callback_request)
    [HttpPost("chat")]
    public async Task<ActionResult<AgentResponse>> Chat([FromBody] AIRequest request, CancellationToken cancellationToken)
    {
        var response = await _aiService.ChatWithToolsAsync(request.Question, cancellationToken);
        return Ok(response);
    }
}