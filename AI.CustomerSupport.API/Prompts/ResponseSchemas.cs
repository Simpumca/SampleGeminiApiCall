namespace AI.CustomerSupport.API.Prompts;

// Step 4: the JSON shape we FORCE Gemini to return (sent as generationConfig.responseSchema).
// Format = OpenAPI schema subset. "description" is read by the model - it is part of the prompt!
// Anonymous objects serialize to JSON as-is; @enum is how C# writes a property named "enum".
public static class ResponseSchemas
{
    public static readonly object SupportTicketAnalysis = new
    {
        type = "OBJECT",
        properties = new
        {
            category = new
            {
                type = "STRING",
                @enum = new[] { "Recharge", "Payment", "Signal", "Pack", "Account", "Other" },
                description = "Main topic of the customer's message."
            },
            urgency = new
            {
                type = "STRING",
                @enum = new[] { "Low", "Medium", "High" },
                description = "High if service is down or money was deducted without service."
            },
            sentiment = new
            {
                type = "STRING",
                @enum = new[] { "Positive", "Neutral", "Negative", "Angry" }
            },
            language = new
            {
                type = "STRING",
                description = "Language of the customer's message: English, Hindi or Hinglish."
            },
            subscriberId = new
            {
                type = "STRING",
                nullable = true,
                description = "Subscriber ID if the customer mentioned one, otherwise null. Never guess."
            },
            needsHumanAgent = new
            {
                type = "BOOLEAN",
                description = "True if the customer is angry, money was deducted without service, or they ask for a human."
            },
            summary = new
            {
                type = "STRING",
                description = "One-line English summary of the issue for the support agent."
            },
            replyToCustomer = new
            {
                type = "STRING",
                description = "Reply to send to the customer, following all system instructions."
            }
        },
        required = new[] { "category", "urgency", "sentiment", "language", "subscriberId", "needsHumanAgent", "summary", "replyToCustomer" },
        propertyOrdering = new[] { "category", "urgency", "sentiment", "language", "subscriberId", "needsHumanAgent", "summary", "replyToCustomer" }
    };
}