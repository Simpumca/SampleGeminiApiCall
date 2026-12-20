namespace AI.CustomerSupport.API.Models;

// Step 5: final answer + a log of which functions the model asked us to run.
// ToolCalls is for LEARNING/debugging - a real frontend would only show Answer.
public class AgentResponse
{
    public string Answer { get; set; } = string.Empty;
    public int GeminiCalls { get; set; }
    public int TotalTokens { get; set; }
    public List<ToolCallLog> ToolCalls { get; set; } = [];
}

public class ToolCallLog
{
    public string Name { get; set; } = string.Empty;
    public string Arguments { get; set; } = string.Empty;
    public object? Result { get; set; }
}
