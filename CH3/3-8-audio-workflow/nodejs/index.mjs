import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import OpenAI from "openai";

const client = new OpenAI();
const dirname = path.dirname(fileURLToPath(import.meta.url));
const speechPath = path.join(dirname, "speech.mp3");
const speechModel = "gpt-4o-mini-tts";
const transcriptionModel = "gpt-4o-transcribe";
const speechText = "歡迎來到 GPT-5.6 API 開發入門。這是一段臺灣繁體中文測試語音。";

console.log(`tts_model=${speechModel}`);
console.log(`transcription_model=${transcriptionModel}`);
console.log();

const speech = await client.audio.speech.create({
  model: speechModel,
  voice: "coral",
  input: speechText,
  instructions: "請用清楚、穩定、適合臺灣技術教學的語氣朗讀。",
});
fs.writeFileSync(speechPath, Buffer.from(await speech.arrayBuffer()));

const transcript = await client.audio.transcriptions.create({
  model: transcriptionModel,
  file: fs.createReadStream(speechPath),
  language: "zh",
  prompt: `請使用臺灣繁體中文逐字轉錄，不要使用簡體中文。音訊內容可能是：${speechText}`,
});

if (!transcript.text) {
  throw new Error("Audio API 沒有回傳轉錄文字。");
}

console.log(`created=${path.basename(speechPath)}`);
console.log("voice_disclosure=此音檔使用 AI 生成語音。");
console.log(`transcript=${transcript.text}`);
