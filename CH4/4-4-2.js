const sdk = require("microsoft-cognitiveservices-speech-sdk");
const fs = require("fs");
const { exec } = require("child_process");
const OpenAI = require("openai");

// OpenAI 設定
const openaiEndpoint = "xxxxxxxx";
const deploymentName = "xxxxxxxx";
const openaiApiKey = "xxxxxxxx";

const client = new OpenAI({
    baseURL: openaiEndpoint,
    apiKey: openaiApiKey,
});

const systemMessage = `
你是一個很會說故事的人，
請用繁體中文來回答，不超過200字。
`;

const question = `
萊恩、伊安與柯克是同一間公司的AI工程師。
請撰寫一小段他們之間在辦公室裡的日常對話。
`;

async function main() {
    // 呼叫 OpenAI API
    const response = await client.responses.create({
        model: deploymentName,
        instructions: systemMessage,
        input: question,
    });

    const resultText = response.output_text;
    console.log(`問: ${question}`);
    console.log(`答: ${resultText}`);

    // 使用時間戳記作為檔名
    const timestamp = Math.floor(Date.now() / 1000);

    // 儲存文字結果
    fs.writeFileSync(`output_${timestamp}.txt`, resultText, "utf-8");

    // Azure Speech 設定
    const speechKey = "xxxxxxx";
    const endpointUrl = "xxxxxxx";

    const speechConfig = sdk.SpeechConfig.fromEndpoint(new URL(endpointUrl), speechKey);
    speechConfig.speechSynthesisVoiceName = "zh-CN-Xiaoxiao:DragonHDFlashLatestNeural";

    // 將音訊儲存到檔案
    const audioFile = `outputaudio_${timestamp}.wav`;
    const audioConfig = sdk.AudioConfig.fromAudioFileOutput(audioFile);

    // 建立 Speech Synthesizer
    const speechSynthesizer = new sdk.SpeechSynthesizer(speechConfig, audioConfig);

    // 執行語音合成
    speechSynthesizer.speakTextAsync(
        resultText,
        (result) => {
            if (result.reason === sdk.ResultReason.SynthesizingAudioCompleted) {
                console.log("Speech synthesized completed");
                console.log(`Audio saved to ${audioFile}`);

                // 關閉 synthesizer 以確保檔案寫入完成
                speechSynthesizer.close();

                // 使用 macOS 的 afplay 播放音訊
                console.log("Playing audio...");
                exec(`afplay ${audioFile}`, (error) => {
                    if (error) {
                        console.log(`Playback error: ${error.message}`);
                    } else {
                        console.log("Playback completed.");
                    }
                });
            } else if (result.reason === sdk.ResultReason.Canceled) {
                const cancellationDetails = sdk.CancellationDetails.fromResult(result);
                console.log(`Speech synthesis canceled: ${cancellationDetails.reason}`);
                if (cancellationDetails.reason === sdk.CancellationReason.Error) {
                    console.log(`Error details: ${cancellationDetails.errorDetails}`);
                }
                speechSynthesizer.close();
            }
        },
        (error) => {
            console.log(`Error: ${error}`);
            speechSynthesizer.close();
        }
    );
}

main().catch(console.error);
