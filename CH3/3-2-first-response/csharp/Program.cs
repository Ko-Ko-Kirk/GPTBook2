#pragma warning disable OPENAI001
using OpenAI.Responses;

string apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
    ?? throw new InvalidOperationException("OPENAI_API_KEY is required.");
string model = Environment.GetEnvironmentVariable("OPENAI_MODEL") ?? "gpt-5.6-luna";

ResponsesClient client = new(apiKey);
CreateResponseOptions options = new()
{
    Model = model,
    Instructions = "請使用臺灣繁體中文，不要使用簡體中文。",
    ReasoningOptions = new ResponseReasoningOptions
    {
        ReasoningEffortLevel = ResponseReasoningEffortLevel.Low,
    },
    MaxOutputTokenCount = 800,
};
options.InputItems.Add(
    ResponseItem.CreateUserMessageItem("請用三句話說明 Responses API 適合用在哪些工作。"));

Console.WriteLine($"model={model}");
Console.WriteLine("reasoning.effort=low");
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
Console.WriteLine();
Console.WriteLine($"response_id={response.Id}");
if (response.Usage is not null)
{
    Console.WriteLine($"tokens={response.Usage.TotalTokenCount}");
}
