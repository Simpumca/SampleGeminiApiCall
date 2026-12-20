using System.Text.Json;
using System.Text.Json.Serialization;

namespace AI.CustomerSupport.API.Services.Gemini;

// These records mirror Gemini's JSON exactly (camelCase is handled by System.Text.Json).
// Only the fields we use are declared; the rest of the JSON is ignored.
// WhenWritingNull = "if this is null, leave it out of the JSON we send".

// ---------- Request:
// {
//   "systemInstruction": { "parts": [ { "text": "You are ..." } ] },                 <-- Step 3 (optional)
//   "contents": [ { "role": "user", "parts": [ { "text": "..." } ] } ],
//   "generationConfig": { "responseMimeType": "application/json", ... },             <-- Step 4 (optional)
//   "tools": [ { "functionDeclarations": [ { "name": ..., "parameters": ... } ] } ]  <-- Step 5 (optional)
// }
public record GeminiRequest(
    List<GeminiContent> Contents,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] GeminiContent? SystemInstruction = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] GeminiGenerationConfig? GenerationConfig = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] List<GeminiTool>? Tools = null);

// Role is "user" or "model" inside contents; systemInstruction has no role, so it is left out of the JSON.
public record GeminiContent(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Role,
    List<GeminiPart> Parts);

// A part holds ONE of these: text, a functionCall (model -> us) or a functionResponse (us -> model).
// ThoughtSignature: Gemini adds it to its parts; we must send it back unchanged in the next round.
public record GeminiPart(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Text = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] GeminiFunctionCall? FunctionCall = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] GeminiFunctionResponse? FunctionResponse = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ThoughtSignature = null);

// ResponseSchema is "object" so any schema shape can be passed (see Prompts/ResponseSchemas.cs).
public record GeminiGenerationConfig(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ResponseMimeType = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] object? ResponseSchema = null);

// ---------- Step 5: function calling ----------
// The "menu" of functions we offer:  "tools": [ { "functionDeclarations": [ ... ] } ]
public record GeminiTool(List<GeminiFunctionDeclaration> FunctionDeclarations);

// One function on the menu: its name, what it does (the model reads this!) and its parameters (a schema).
public record GeminiFunctionDeclaration(string Name, string Description, object Parameters);

// Model -> us:  { "functionCall": { "name": "get_recharge_status", "args": { "subscriberId": "..." } } }
// Args is a JsonElement because every function has different arguments.
public record GeminiFunctionCall(
    string Name,
    JsonElement? Args,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Id = null);

// Us -> model:  { "functionResponse": { "name": "get_recharge_status", "response": { ...result... } } }
public record GeminiFunctionResponse(
    string Name,
    object Response,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Id = null);

// ---------- Response: { "candidates": [...], "usageMetadata": {...}, "modelVersion": "..." }
public record GeminiResponse(
    List<GeminiCandidate>? Candidates,
    GeminiUsage? UsageMetadata,
    string? ModelVersion);

public record GeminiCandidate(GeminiContent? Content, string? FinishReason);

public record GeminiUsage(
    int PromptTokenCount,
    int CandidatesTokenCount,
    int ThoughtsTokenCount,
    int TotalTokenCount);