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
        string key = "xxxxxxxx";
        string endpoint = "xxxxxxxxx";

        // 建立 TextAnalyticsClient
        var credential = new AzureKeyCredential(key);
        var client = new TextAnalyticsClient(new Uri(endpoint), credential);

        // 要分析的文件
        var documents = new List<string>
        {
            @"
            萊恩：「在桃園的購物中心逛街」。
            伊安：「在高雄的辦公室裡寫程式」。
            柯克：「在台中的市區開車兜風」。
            "
        };

        // 執行實體辨識
        var response = await client.RecognizeEntitiesBatchAsync(documents, language: "zh");

        foreach (var docResult in response.Value)
        {
            if (!docResult.HasError)
            {
                Console.WriteLine(documents[0]);
                foreach (var entity in docResult.Entities)
                {
                    Console.WriteLine($"\t詞: {entity.Text}, 分類: {entity.Category}, 子分類: {entity.SubCategory}, 信心分數: {entity.ConfidenceScore}");
                }
            }
            else
            {
                Console.WriteLine($"錯誤: {docResult.Error.Message}");
            }
        }
    }
}
