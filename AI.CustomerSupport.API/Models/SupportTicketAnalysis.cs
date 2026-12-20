using System.Text.Json.Serialization;

namespace AI.CustomerSupport.API.Models;

// Step 4: the AI's answer as DATA, not free text.
// Our C# code can now make decisions on it (route ticket, alert agent, store in DB).
public class SupportTicketAnalysis
{
    public TicketCategory Category { get; set; }
    public TicketUrgency Urgency { get; set; }
    public CustomerSentiment Sentiment { get; set; }
    public string Language { get; set; } = string.Empty;
    public string? SubscriberId { get; set; }
    public bool NeedsHumanAgent { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string ReplyToCustomer { get; set; } = string.Empty;
}

// Enum names MUST match the "enum" values in ResponseSchemas exactly.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TicketCategory { Recharge, Payment, Signal, Pack, Account, Other }

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TicketUrgency { Low, Medium, High }

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CustomerSentiment { Positive, Neutral, Negative, Angry }