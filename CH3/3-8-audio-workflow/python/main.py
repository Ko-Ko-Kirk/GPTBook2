from pathlib import Path

from dotenv import load_dotenv
from openai import OpenAI


load_dotenv()
client = OpenAI()
speech_path = Path(__file__).with_name("speech.mp3")
speech_model = "gpt-4o-mini-tts"
transcription_model = "gpt-4o-transcribe"
speech_text = "歡迎來到 GPT-5.6 API 開發入門。這是一段臺灣繁體中文測試語音。"

print(f"tts_model={speech_model}")
print(f"transcription_model={transcription_model}")
print()

with client.audio.speech.with_streaming_response.create(
    model=speech_model,
    voice="coral",
    input=speech_text,
    instructions="請用清楚、穩定、適合臺灣技術教學的語氣朗讀。",
) as response:
    response.stream_to_file(speech_path)

with speech_path.open("rb") as audio_file:
    transcript = client.audio.transcriptions.create(
        model=transcription_model,
        file=audio_file,
        language="zh",
        prompt=(
            "請使用臺灣繁體中文逐字轉錄，不要使用簡體中文。"
            f"音訊內容可能是：{speech_text}"
        ),
    )

if not transcript.text:
    raise RuntimeError("Audio API 沒有回傳轉錄文字。")

print(f"created={speech_path.name}")
print("voice_disclosure=此音檔使用 AI 生成語音。")
print(f"transcript={transcript.text}")
