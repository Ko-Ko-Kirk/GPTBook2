using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.CognitiveServices.Speech;
using Microsoft.CognitiveServices.Speech.Audio;
using Microsoft.Extensions.Configuration;
using OpenAI;
using OpenAI.Chat;

class Program
{
    static async Task Main(string[] args)
    {
        
        // Azure OpenAI 設定
        string openAiEndpoint = "xxxxxxx";
        string deploymentName = "xxxxxxx";
        string openAiApiKey = "xxxxxxx";

        // 建立 OpenAI Client
        var openAiClient = new OpenAIClient(
            new System.ClientModel.ApiKeyCredential(openAiApiKey),
            new OpenAIClientOptions { Endpoint = new Uri(openAiEndpoint) }
        );

        string systemMessage = @"
        你是一個很會說故事的人，
        請用繁體中文來回答，不超過200字。
        ";

        string question = @"
        萊恩、伊安與柯克是同一間公司的AI工程師。
        請撰寫一小段他們之間在辦公室裡的日常對話。
        ";

        // 呼叫 OpenAI Chat API
        var chatClient = openAiClient.GetChatClient(deploymentName);
        var messages = new ChatMessage[]
        {
            new SystemChatMessage(systemMessage),
            new UserChatMessage(question)
        };
        
        var response = await chatClient.CompleteChatAsync(messages);
        string responseText = response.Value.Content[0].Text;

        Console.WriteLine($"問: {question}");
        Console.WriteLine($"答: {responseText}");

        // 儲存結果至文字檔（使用時間戳記作為檔名）
        long timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        await File.WriteAllTextAsync($"output_{timestamp}.txt", responseText);

        // Azure Speech 設定
        string speechKey = "xxxxxx";
        string speechEndpointUrl = "xxxxxx";

        // 建立 SpeechConfig
        var speechConfig = SpeechConfig.FromEndpoint(new Uri(speechEndpointUrl), speechKey);
        speechConfig.SpeechSynthesisVoiceName = "zh-CN-Xiaoxiao:DragonHDFlashLatestNeural";

        // 儲存至音訊檔案
        using var audioConfigSaveToFile = AudioConfig.FromWavFileOutput($"outputaudio_{timestamp}.wav");

        // 建立 SpeechSynthesizer
        using var speechSynthesizer = new SpeechSynthesizer(speechConfig, audioConfigSaveToFile);

        // 執行語音合成
        var result = await speechSynthesizer.SpeakTextAsync(responseText);

        // 檢查結果
        if (result.Reason == ResultReason.SynthesizingAudioCompleted)
        {
            Console.WriteLine("Speech synthesized completed");
        }
        else if (result.Reason == ResultReason.Canceled)
        {
            var cancellationDetails = SpeechSynthesisCancellationDetails.FromResult(result);
            Console.WriteLine($"Speech synthesis canceled: {cancellationDetails.Reason}");
            
            if (cancellationDetails.Reason == CancellationReason.Error)
            {
                Console.WriteLine($"Error details: {cancellationDetails.ErrorDetails}");
            }
        }
    }
}
