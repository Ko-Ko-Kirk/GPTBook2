import azure.cognitiveservices.speech as speechsdk
from configparser import ConfigParser

config = ConfigParser()
config.read("config.ini")

from openai import OpenAI

endpoint = "https://xxxxxxxx.azure.com/openai/v1/"
deployment_name = "gpt-5.2-chat"
api_key = "xxxxxxxxxxxxx"

client = OpenAI(base_url=endpoint, api_key=api_key)

system_message = """
你是一個很會說故事的人，
請用繁體中文來回答，不超過200字。
"""
question = """
萊恩、伊安與柯克是同一間公司的AI工程師。
請撰寫一小段他們之間在辦公室裡的日常對話。
"""

response = client.responses.create(
    model=deployment_name,
    instructions=system_message,
    input=question,
)

print(f"問: {question}")
print(f"答: {response.output_text}")

result = response.output_text

# Save the result to a text file
# Use the time stamp as the file name
import time

timestamp = int(time.time())
with open(f"output_{timestamp}.txt", "w", encoding="utf-8") as f:
    f.write(result)

speech_key = config.get("AzureAI", "KEY")
endpoint_url = config.get("AzureAI", "END_POINT")

speech_config = speechsdk.SpeechConfig(subscription=speech_key, endpoint=endpoint_url)
speech_config.speech_synthesis_voice_name = "zh-CN-Xiaoxiao:DragonHDFlashLatestNeural"

audio_config_speak_out = speechsdk.audio.AudioOutputConfig(use_default_speaker=True)
audio_config_save_to_file = speechsdk.audio.AudioOutputConfig(
    filename=f"outputaudio_{timestamp}.wav"
)

# use the default speaker as audio output.
speech_synthesizer = speechsdk.SpeechSynthesizer(
    speech_config=speech_config, audio_config=audio_config_save_to_file
)

text = result

result = speech_synthesizer.speak_text_async(text).get()
# Check result
if result.reason == speechsdk.ResultReason.SynthesizingAudioCompleted:
    print("Speech synthesized completed")
elif result.reason == speechsdk.ResultReason.Canceled:
    cancellation_details = result.cancellation_details
    print("Speech synthesis canceled: {}".format(cancellation_details.reason))
    if cancellation_details.reason == speechsdk.CancellationReason.Error:
        print("Error details: {}".format(cancellation_details.error_details))
