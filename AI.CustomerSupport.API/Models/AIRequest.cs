using System.ComponentModel.DataAnnotations;

namespace AI.CustomerSupport.API.Models;

// What the frontend sends to OUR API.
public class AIRequest
{
    [Required]
    [StringLength(2000, MinimumLength = 2)]
    public string Question { get; set; } = string.Empty;

    // LEARNING ONLY: lets you compare answers with and without the system prompt.
    // A real frontend must NOT be able to switch the system prompt off - remove this later.
    public bool UseSystemPrompt { get; set; } = true;
}