#pragma warning disable OPENAI001
using System.Text.Encodings.Web;
using System.Text.Json;
using OpenAI.Responses;

string apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
    ?? throw new InvalidOperationException("OPENAI_API_KEY is required.");
string model = Environment.GetEnvironmentVariable("OPENAI_MODEL") ?? "gpt-5.6-luna";
const int MaxToolRounds = 4;

Dictionary<string, object> GetInventory(string productName)
{
    Dictionary<string, (int Stock, string Location)> inventory = new()
    {
        ["咖啡豆"] = (12, "A1"),
        ["濾杯"] = (5, "B2"),
        ["手沖壺"] = (0, "C1"),
    };

    if (!inventory.TryGetValue(productName, out var item))
    {
        return new() { ["found"] = false, ["product_name"] = productName };
    }

    return new()
    {
        ["found"] = true,
        ["product_name"] = productName,
        ["stock"] = item.Stock,
        ["location"] = item.Location,
    };
}

Dictionary<string, object> ExecuteTool(string functionName, string argumentsJson)
{
    if (functionName != "get_inventory")
    {
        return new() { ["error"] = "unsupported_tool", ["tool"] = functionName };
    }

    try
    {
        using JsonDocument arguments = JsonDocument.Parse(argumentsJson);
        if (arguments.RootElement.ValueKind != JsonValueKind.Object)
        {
            return new() { ["error"] = "invalid_arguments" };
        }

        List<JsonProperty> properties = arguments.RootElement.EnumerateObject().ToList();
        if (properties.Count != 1
            || properties[0].Name != "product_name"
            || properties[0].Value.ValueKind != JsonValueKind.String)
        {
            return new() { ["error"] = "invalid_arguments" };
        }

        string productName = properties[0].Value.GetString()?.Trim() ?? "";
        if (productName.Length is < 1 or > 40)
        {
            return new() { ["error"] = "product_name_length_out_of_range" };
        }

        return GetInventory(productName);
    }
    catch (JsonException)
    {
        return new() { ["error"] = "invalid_json" };
    }
}

void RequireCompleted(ResponseResult response)
{
    if (response.Status != ResponseStatus.Completed)
    {
        string reason = response.IncompleteStatusDetails?.Reason?.ToString() ?? "unknown";
        throw new InvalidOperationException($"回應未完成：{response.Status} ({reason})");
    }
}

JsonSerializerOptions jsonOptions = new()
{
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
};
string parametersJson = """
{
  "type": "object",
  "properties": {
    "product_name": { "type": "string", "minLength": 1, "maxLength": 40 }
  },
  "required": ["product_name"],
  "additionalProperties": false
}
""";

ResponsesClient client = new(apiKey);
CreateResponseOptions firstOptions = new()
{
    Model = model,
    Instructions = "請使用臺灣繁體中文，不要使用簡體中文。",
    ToolChoice = ResponseToolChoice.CreateRequiredChoice(),
    ParallelToolCallsEnabled = false,
    ReasoningOptions = new ResponseReasoningOptions
    {
        ReasoningEffortLevel = ResponseReasoningEffortLevel.Low,
    },
    MaxOutputTokenCount = 800,
};
ResponseTool CreateInventoryTool() => ResponseTool.CreateFunctionTool(
    "get_inventory",
    BinaryData.FromString(parametersJson),
    true,
    "查詢本地商品庫存與存放位置。");

firstOptions.Tools.Add(CreateInventoryTool());
firstOptions.InputItems.Add(
    ResponseItem.CreateUserMessageItem("請問手沖壺還有庫存嗎？請回答給門市人員。"));

Console.WriteLine($"model={model}");
Console.WriteLine("tool_choice=required");
Console.WriteLine();

ResponseResult response = await client.CreateResponseAsync(firstOptions);
int toolRound = 0;
string finalAnswer;

while (true)
{
    RequireCompleted(response);
    List<FunctionCallResponseItem> functionCalls = response.OutputItems
        .OfType<FunctionCallResponseItem>()
        .ToList();

    if (functionCalls.Count == 0)
    {
        finalAnswer = response.GetOutputText();
        if (string.IsNullOrWhiteSpace(finalAnswer))
        {
            throw new InvalidOperationException("模型沒有產生工具呼叫或最終回答。");
        }
        break;
    }
    if (toolRound >= MaxToolRounds)
    {
        throw new InvalidOperationException($"工具呼叫超過 {MaxToolRounds} 輪，已停止。");
    }

    toolRound += 1;
    CreateResponseOptions nextOptions = new()
    {
        Model = model,
        Instructions = "請使用臺灣繁體中文，不要使用簡體中文。",
        PreviousResponseId = response.Id,
        ParallelToolCallsEnabled = false,
        ReasoningOptions = new ResponseReasoningOptions
        {
            ReasoningEffortLevel = ResponseReasoningEffortLevel.Low,
        },
        MaxOutputTokenCount = 800,
    };
    nextOptions.Tools.Add(CreateInventoryTool());

    foreach (FunctionCallResponseItem functionCall in functionCalls)
    {
        string argumentsJson = functionCall.FunctionArguments.ToString();
        Dictionary<string, object> toolResult = ExecuteTool(
            functionCall.FunctionName,
            argumentsJson);
        string toolResultJson = JsonSerializer.Serialize(toolResult, jsonOptions);

        Console.WriteLine($"tool_round={toolRound}");
        Console.WriteLine($"tool_call={functionCall.FunctionName}");
        Console.WriteLine($"arguments={argumentsJson}");
        Console.WriteLine($"tool_result={toolResultJson}");

        nextOptions.InputItems.Add(
            ResponseItem.CreateFunctionCallOutputItem(functionCall.CallId, toolResultJson));
    }

    response = await client.CreateResponseAsync(nextOptions);
}

Console.WriteLine();
Console.WriteLine("final_answer:");
Console.WriteLine(finalAnswer);
