#pragma warning disable OPENAI001
using OpenAI.Responses;

string apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
    ?? throw new InvalidOperationException("OPENAI_API_KEY is required.");
string model = Environment.GetEnvironmentVariable("OPENAI_MODEL") ?? "gpt-5.6-luna";
string prompt = """
請分析以下 bug report。
請輸出四段：問題摘要、可能原因、修正步驟、風險提醒。
若資訊不足，請明確列出需要補充的資料。
回答請適合工程師閱讀，不要寫客服話術。
每段最多兩句。

Bug report：使用者在月底匯出報表時，UTC+8 訂單會少一天。
""";

ResponsesClient client = new(apiKey);
CreateResponseOptions options = new()
{
    Model = model,
    Instructions = "你是協助工程團隊釐清問題的技術分析助理。請使用臺灣繁體中文，不要使用簡體中文。",
    ReasoningOptions = new ResponseReasoningOptions
    {
        ReasoningEffortLevel = ResponseReasoningEffortLevel.Medium,
    },
    MaxOutputTokenCount = 1200,
};
options.InputItems.Add(ResponseItem.CreateUserMessageItem(prompt));

Console.WriteLine($"model={model}");
Console.WriteLine("reasoning.effort=medium");
Console.WriteLine();

ResponseResult response = await client.CreateResponseAsync(options);
if (response.Status == ResponseStatus.Incomplete)
{
    throw new InvalidOperationException($"回應未完成：{response.IncompleteStatusDetails?.Reason}");
}

string outputText = response.GetOutputText();
if (string.IsNullOrWhiteSpace(outputText))
{
    throw new InvalidOperationException("API 沒有回傳可顯示的文字。");
}

Console.WriteLine(outputText);
