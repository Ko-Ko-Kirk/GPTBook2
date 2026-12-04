import azure.cognitiveservices.speech as speechsdk

speech_key = "xxxxxxx"
endpoint_url = "xxxxxxx"

speech_config = speechsdk.SpeechConfig(subscription=speech_key, endpoint=endpoint_url)
speech_config.speech_synthesis_voice_name = "en-US-Ava:DragonHDLatestNeural"

audio_config_speak_out = speechsdk.audio.AudioOutputConfig(use_default_speaker=True)
audio_config_save_to_file = speechsdk.audio.AudioOutputConfig(
    filename="outputaudio.wav"
)

# use the default speaker as audio output.
speech_synthesizer = speechsdk.SpeechSynthesizer(
    speech_config=speech_config, audio_config=audio_config_speak_out
)

text = """
Hello, Microsoft Foundry!
"""

result = speech_synthesizer.speak_text_async(text).get()
# Check result
if result.reason == speechsdk.ResultReason.SynthesizingAudioCompleted:
    print("Speech synthesized for text [{}]".format(text))
elif result.reason == speechsdk.ResultReason.Canceled:
    cancellation_details = result.cancellation_details
    print("Speech synthesis canceled: {}".format(cancellation_details.reason))
    if cancellation_details.reason == speechsdk.CancellationReason.Error:
        print("Error details: {}".format(cancellation_details.error_details))
