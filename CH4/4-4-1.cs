using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.CognitiveServices.Speech;
using Microsoft.CognitiveServices.Speech.Audio;
using Microsoft.Extensions.Configuration;

class Program
{
    static async Task Main(string[] args)
    {

        string speechKey = "xxxxxxx";
        string endpointUrl = "xxxxxxx";

        // 建立 SpeechConfig
        var speechConfig = SpeechConfig.FromEndpoint(new Uri(endpointUrl), speechKey);
        speechConfig.SpeechSynthesisVoiceName = "en-US-Ava:DragonHDLatestNeural";

        // 使用預設喇叭作為音訊輸出
        using var audioConfigSpeakOut = AudioConfig.FromDefaultSpeakerOutput();
        
        // 如需儲存至檔案，可使用以下設定
        // using var audioConfigSaveToFile = AudioConfig.FromWavFileOutput("outputaudio.wav");

        // 建立 SpeechSynthesizer
        using var speechSynthesizer = new SpeechSynthesizer(speechConfig, audioConfigSpeakOut);

        string text = @"Hello, Microsoft Foundry!";

        // 執行語音合成
        var result = await speechSynthesizer.SpeakTextAsync(text);

        // 檢查結果
        if (result.Reason == ResultReason.SynthesizingAudioCompleted)
        {
            Console.WriteLine($"Speech synthesized for text [{text}]");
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
