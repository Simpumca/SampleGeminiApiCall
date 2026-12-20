using System.Collections.Concurrent;
using System.Text.Json;
using AI.CustomerSupport.API.Services.Gemini;

namespace AI.CustomerSupport.API.Services.Tools;

// Step 5: the REAL C# functions the model is allowed to ask for.
// The model never runs these. It only says "please call X with these arguments"; WE run them.
// Data here is FAKE (in memory). In a real app these would call your database or billing API.
public class SupportTools
{
    private readonly ILogger<SupportTools> _logger;

    // Fake billing data: Subscriber ID -> last recharge
    private static readonly Dictionary<string, RechargeRecord> Recharges = new()
    {
        ["02512345678"] = new(450, "2026-12-17", "Failed", "Money deducted. Refund in process, 3-5 working days."),
        ["02598765432"] = new(350, "2026-12-19", "Success", null),
    };

    // Fake ticket system: ticket ID -> reason
    private readonly ConcurrentDictionary<string, string> _callbacks = new();

    public SupportTools(ILogger<SupportTools> logger)
    {
        _logger = logger;
    }

    // ---------- 1. The menu: what we tell Gemini about our functions ----------
    // Name + Description + Parameters. The model decides WHEN to call a function by reading the Description.
    public static readonly GeminiTool Declarations = new(
    [
        new GeminiFunctionDeclaration(
            Name: "get_recharge_status",
            Description: "Get the last recharge of a subscriber: amount, date, status and refund info. " +
                         "Use when the customer asks about a recharge or payment and has given a Subscriber ID.",
            Parameters: new
            {
                type = "OBJECT",
                properties = new
                {
                    subscriberId = new { type = "STRING", description = "11-digit Subscriber ID, digits only." }
                },
                required = new[] { "subscriberId" }
            }),

        new GeminiFunctionDeclaration(
            Name: "create_callback_request",
            Description: "Create a ticket so a human agent calls the customer back. " +
                         "Use only when the customer asks for a human, or money was deducted but service is not working.",
            Parameters: new
            {
                type = "OBJECT",
                properties = new
                {
                    subscriberId = new { type = "STRING", description = "11-digit Subscriber ID, digits only." },
                    reason = new { type = "STRING", description = "One-line reason for the callback, in English." }
                },
                required = new[] { "subscriberId", "reason" }
            })
    ]);

    // ---------- 2. The dispatcher: model says a name -> we run the matching C# method ----------
    public object Execute(GeminiFunctionCall call)
    {
        _logger.LogInformation("Tool requested: {Name}({Args})", call.Name, call.Args?.GetRawText());

        return call.Name switch
        {
            "get_recharge_status" => GetRechargeStatus(ReadString(call.Args, "subscriberId")),
            "create_callback_request" => CreateCallbackRequest(ReadString(call.Args, "subscriberId"), ReadString(call.Args, "reason")),
            _ => new { error = $"Unknown function '{call.Name}'" }
        };
    }

    // ---------- 3. The actual functions ----------
    private object GetRechargeStatus(string? subscriberId)
    {
        // NEVER trust the model's arguments - validate them like user input
        if (!IsValidSubscriberId(subscriberId))
            return new { error = "Invalid Subscriber ID. It must be 11 digits." };

        if (!Recharges.TryGetValue(subscriberId!, out var recharge))
            return new { found = false, message = "No subscriber found with this ID." };

        return new
        {
            found = true,
            amount = recharge.Amount,
            date = recharge.Date,
            status = recharge.Status,
            refund = recharge.RefundInfo
        };
    }

    private object CreateCallbackRequest(string? subscriberId, string? reason)
    {
        if (!IsValidSubscriberId(subscriberId))
            return new { error = "Invalid Subscriber ID. It must be 11 digits." };

        var ticketId = $"CB-{Random.Shared.Next(100000, 999999)}";
        _callbacks[ticketId] = $"{subscriberId}: {reason}";
        _logger.LogWarning("CALLBACK TICKET {TicketId} created for {SubscriberId}: {Reason}", ticketId, subscriberId, reason);

        return new
        {
            ticketId,
            message = "A human agent will call the registered mobile number within 4 hours."
        };
    }

    // ---------- helpers ----------
    private static bool IsValidSubscriberId(string? id) =>
        id is { Length: 11 } && id.All(char.IsDigit);

    // Reads one string argument from the model's args JSON, e.g. { "subscriberId": "02512345678" }
    private static string? ReadString(JsonElement? args, string name) =>
        args is { ValueKind: JsonValueKind.Object } a && a.TryGetProperty(name, out var value) ? value.ToString() : null;

    private record RechargeRecord(int Amount, string Date, string Status, string? RefundInfo);
}
