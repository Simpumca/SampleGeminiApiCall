namespace AI.CustomerSupport.API.Models;

// What OUR API returns to the frontend.
// Note: frontend never sees Gemini's raw format - only this clean shape.
public class AIResponse
{
    public string Answer { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
    public int ThinkingTokens { get; set; }
    public int TotalTokens { get; set; }
}