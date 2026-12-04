#pragma warning disable OPENAI001
using OpenAI.Conversations;
using OpenAI.Responses;

string apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
    ?? throw new InvalidOperationException("OPENAI_API_KEY is required.");
string model = Environment.GetEnvironmentVariable("OPENAI_MODEL") ?? "gpt-5.6-luna";

ConversationClient conversationClient = new(apiKey);
ConversationResource conversation = await conversationClient.CreateConversationAsync(
    new ConversationCreationOptions(),
    CancellationToken.None);
ResponsesClient responsesClient = new(apiKey);

Console.WriteLine($"model={model}");
Console.WriteLine($"conversation_id={conversation.Id}");
Console.WriteLine();

try
{
    CreateResponseOptions firstOptions = new()
    {
        Model = model,
        ConversationOptions = new ResponseConversationOptions(conversation.Id),
        Instructions = "請使用臺灣繁體中文，不要使用簡體中文。",
        ReasoningOptions = new ResponseReasoningOptions
        {
            ReasoningEffortLevel = ResponseReasoningEffortLevel.Low,
        },
        MaxOutputTokenCount = 800,
    };
    firstOptions.InputItems.Add(ResponseItem.CreateUserMessageItem(
        "請記住：我們要做一個 AI 文章摘要 API，給部落格後台使用。請簡短確認。"));

    ResponseResult first = await responsesClient.CreateResponseAsync(firstOptions);
    if (first.Status == ResponseStatus.Incomplete)
    {
        throw new InvalidOperationException($"第一輪未完成：{first.IncompleteStatusDetails?.Reason}");
    }

    Console.WriteLine("ROUND 1");
    Console.WriteLine(first.GetOutputText());

    CreateResponseOptions secondOptions = new()
    {
        Model = model,
        ConversationOptions = new ResponseConversationOptions(conversation.Id),
        Instructions = "請使用臺灣繁體中文，不要使用簡體中文。",
        ReasoningOptions = new ResponseReasoningOptions
        {
            ReasoningEffortLevel = ResponseReasoningEffortLevel.Low,
        },
        MaxOutputTokenCount = 1000,
    };
    secondOptions.InputItems.Add(ResponseItem.CreateUserMessageItem(
        "請接著列出這個 API 應該提供的三個 endpoint，並延續上一輪的產品情境。"));

    ResponseResult second = await responsesClient.CreateResponseAsync(secondOptions);
    if (second.Status == ResponseStatus.Incomplete)
    {
        throw new InvalidOperationException($"第二輪未完成：{second.IncompleteStatusDetails?.Reason}");
    }

    Console.WriteLine();
    Console.WriteLine("ROUND 2");
    Console.WriteLine(second.GetOutputText());
}
finally
{
    await conversationClient.DeleteConversationAsync(conversation.Id, CancellationToken.None);
}

Console.WriteLine();
Console.WriteLine("conversation_deleted=true");
