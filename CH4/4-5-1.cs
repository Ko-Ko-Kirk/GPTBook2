using System;
using System.IO;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using Azure;
using Azure.AI.TextAnalytics;

class Program
{
    static async Task Main(string[] args)
    {
        
        // Azure Language 設定
        string key = "xxxxxxx";
        string endpoint = "xxxxxxxx";

        // 建立 TextAnalyticsClient
        var credential = new AzureKeyCredential(key);
        var client = new TextAnalyticsClient(new Uri(endpoint), credential);

        // 要分析的文件
        var documents = new List<string>
        {
            @"萊恩：「今天不開心」。
            伊安：「今天真開心」。
            柯克：「今天普普通通」。"
        };

        // 執行情緒分析
        var options = new AnalyzeSentimentOptions
        {
            IncludeOpinionMining = true
        };

        var response = await client.AnalyzeSentimentBatchAsync(documents, language: "zh", options);

        foreach (var result in response.Value)
        {
            if (!result.HasError)
            {
                Console.WriteLine($"整體情緒 : {result.DocumentSentiment.Sentiment}");
                foreach (var sentence in result.DocumentSentiment.Sentences)
                {
                    Console.WriteLine($"句子 : {sentence.Text}");
                    Console.WriteLine($"句子情緒 : {sentence.Sentiment}");
                }
            }
            else
            {
                Console.WriteLine($"錯誤: {result.Error.Message}");
            }
        }
    }
}
