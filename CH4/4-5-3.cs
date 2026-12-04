using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using Azure;
using Azure.AI.TextAnalytics;
using OpenAI;
using OpenAI.Chat;

class Program
{
    static TextAnalyticsClient? textClient;
    static ChatClient? chatClient;

    static async Task Main(string[] args)
    {
        
        // Azure OpenAI 設定
        string openAiEndpoint = "xxxxxx";
        string deploymentName = "xxxxxx";
        string openAiApiKey = "xxxxxx";

        // 建立 OpenAI Client
        var openAiClient = new OpenAIClient(
            new System.ClientModel.ApiKeyCredential(openAiApiKey),
            new OpenAIClientOptions { Endpoint = new Uri(openAiEndpoint) }
        );
        chatClient = openAiClient.GetChatClient(deploymentName);

        // Azure Language 設定
        string langKey = "xxxxxx";
        string langEndpoint = "xxxxxx";

        // 建立 TextAnalyticsClient
        var credential = new AzureKeyCredential(langKey);
        textClient = new TextAnalyticsClient(new Uri(langEndpoint), credential);

        // 第一步：使用 OpenAI 生成故事
        string systemMessage = @"
        你是一個很會說故事的人，
        請用繁體中文來回答，不超過200字。
        ";

        string question = @"
        萊恩、伊安與柯克是同一間公司的生成式AI應用開發工程師。
        請撰寫一小段他們之間在辦公室裡的日常對話。
        有人是開心的、有人是不開心的、有人是普通的。
        ";

        var messages = new ChatMessage[]
        {
            new SystemChatMessage(systemMessage),
            new UserChatMessage(question)
        };

        var response = await chatClient.CompleteChatAsync(messages);
        string story = response.Value.Content[0].Text;

        Console.WriteLine($"問: {question}");
        Console.WriteLine($"答: {story}");
        Console.WriteLine();

        // 第二步：執行情緒分析
        string sentenceSentiments = await AnalyzeSentiment(story);

        // 第三步：執行實體辨識
        string analysisEntities = await RecognizeEntities(story);

        // 第四步：使用 OpenAI 分析結果
        string analysisSystemMessage = @"
        你是一個很會分析事情的人，
        請用繁體中文來回答，不超過200字。
        ";

        string analysisQuestion = $@"
        請根據Azure AI分析的結果，來說明：
        列出故事中的人物名字，以及他們的心情狀態。
        故事人事時地物分析結果:
        {analysisEntities}
        故事句子情緒分析結果:
        {sentenceSentiments}
        ";

        var analysisMessages = new ChatMessage[]
        {
            new SystemChatMessage(analysisSystemMessage),
            new UserChatMessage(analysisQuestion)
        };

        var analysisResponse = await chatClient.CompleteChatAsync(analysisMessages);
        string analysisResult = analysisResponse.Value.Content[0].Text;

        Console.WriteLine($"問: {analysisQuestion}");
        Console.WriteLine($"答: {analysisResult}");
    }

    static async Task<string> AnalyzeSentiment(string story)
    {
        var documents = new List<string> { story };
        var options = new AnalyzeSentimentOptions { IncludeOpinionMining = true };

        var response = await textClient!.AnalyzeSentimentBatchAsync(documents, language: "zh", options);

        var sentenceSentiments = new StringBuilder();

        foreach (var docResult in response.Value)
        {
            if (!docResult.HasError)
            {
                Console.WriteLine($"整體情緒 : {docResult.DocumentSentiment.Sentiment}");
                foreach (var sentence in docResult.DocumentSentiment.Sentences)
                {
                    Console.WriteLine($"句子 : {sentence.Text}");
                    Console.WriteLine($"句子情緒 : {sentence.Sentiment}");
                    sentenceSentiments.AppendLine($"句子 : {sentence.Text} 情緒 : {sentence.Sentiment}");
                }
            }
            else
            {
                Console.WriteLine($"錯誤: {docResult.Error.Message}");
            }
        }
        Console.WriteLine();

        return sentenceSentiments.ToString();
    }

    static async Task<string> RecognizeEntities(string story)
    {
        var documents = new List<string> { story };

        var response = await textClient!.RecognizeEntitiesBatchAsync(documents, language: "zh");

        var analysisEntities = new StringBuilder();

        foreach (var docResult in response.Value)
        {
            if (!docResult.HasError)
            {
                Console.WriteLine(story);
                foreach (var entity in docResult.Entities)
                {
                    Console.WriteLine($"\t詞: {entity.Text}, 分類: {entity.Category}, 子分類: {entity.SubCategory}, 信心分數: {entity.ConfidenceScore}");
                    analysisEntities.AppendLine($"詞: {entity.Text}, 分類: {entity.Category}, 子分類: {entity.SubCategory}, 信心分數: {entity.ConfidenceScore}");
                }
            }
            else
            {
                Console.WriteLine($"錯誤: {docResult.Error.Message}");
            }
        }
        Console.WriteLine();

        return analysisEntities.ToString();
    }
}
