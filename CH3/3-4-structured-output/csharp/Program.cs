#pragma warning disable OPENAI001
using System.Text.Encodings.Web;
using System.Text.Json;
using OpenAI.Responses;

string apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
    ?? throw new InvalidOperationException("OPENAI_API_KEY is required.");
string model = Environment.GetEnvironmentVariable("OPENAI_MODEL") ?? "gpt-5.6-luna";
string schemaJson = """
{
  "type": "object",
  "properties": {
    "title": { "type": "string" },
    "severity": { "type": "string", "enum": ["low", "medium", "high", "critical"] },
    "root_cause": { "type": "string" },
    "fix_steps": { "type": "array", "items": { "type": "string" } },
    "risk_level": { "type": "string", "enum": ["low", "medium", "high"] }
  },
  "required": ["title", "severity", "root_cause", "fix_steps", "risk_level"],
  "additionalProperties": false
}
""";

ResponsesClient client = new(apiKey);
CreateResponseOptions options = new()
{
    Model = model,
    Instructions = "請使用臺灣繁體中文，不要使用簡體中文。",
    ReasoningOptions = new ResponseReasoningOptions
    {
        ReasoningEffortLevel = ResponseReasoningEffortLevel.Medium,
    },
    TextOptions = new ResponseTextOptions
    {
        TextFormat = ResponseTextFormat.CreateJsonSchemaFormat(
            "bug_summary",
            BinaryData.FromString(schemaJson),
            "Bug 分析結果",
            true),
    },
    MaxOutputTokenCount = 1600,
};
options.InputItems.Add(
    ResponseItem.CreateUserMessageItem("分析 bug：月底匯出報表時，UTC+8 訂單會少一天。"));

Console.WriteLine($"model={model}");
Console.WriteLine("output_schema=BugSummary");
Console.WriteLine();

ResponseResult response = await client.CreateResponseAsync(options);
if (response.Status == ResponseStatus.Incomplete)
{
    throw new InvalidOperationException($"回應未完成：{response.IncompleteStatusDetails?.Reason}");
}

string? refusal = response.OutputItems
    .OfType<MessageResponseItem>()
    .SelectMany(item => item.Content)
    .Select(part => part.Refusal)
    .FirstOrDefault(text => !string.IsNullOrWhiteSpace(text));
if (refusal is not null)
{
    throw new InvalidOperationException($"模型拒絕回答：{refusal}");
}

string outputText = response.GetOutputText();
if (string.IsNullOrWhiteSpace(outputText))
{
    throw new InvalidOperationException("回應完成，但沒有取得結構化資料。");
}

using JsonDocument document = JsonDocument.Parse(outputText);
Console.WriteLine(JsonSerializer.Serialize(document.RootElement, new JsonSerializerOptions
{
    WriteIndented = true,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
}));
