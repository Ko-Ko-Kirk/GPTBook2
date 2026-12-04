const sdk = require("microsoft-cognitiveservices-speech-sdk");
const fs = require("fs");
const { exec } = require("child_process");

const speechKey = "xxxxxxxxx";
const endpointUrl = "xxxxxxxxx";

// 建立 Speech Config
const speechConfig = sdk.SpeechConfig.fromEndpoint(new URL(endpointUrl), speechKey);
speechConfig.speechSynthesisVoiceName = "en-US-Ava:DragonHDLatestNeural";

// 將音訊儲存到檔案
const audioFile = "outputaudio.wav";
const audioConfig = sdk.AudioConfig.fromAudioFileOutput(audioFile);

// 建立 Speech Synthesizer
const speechSynthesizer = new sdk.SpeechSynthesizer(speechConfig, audioConfig);

const text = `
Hello, Microsoft Foundry!
`;

// 執行語音合成
speechSynthesizer.speakTextAsync(
    text,
    (result) => {
        if (result.reason === sdk.ResultReason.SynthesizingAudioCompleted) {
            console.log(`Speech synthesized for text [${text}]`);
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
