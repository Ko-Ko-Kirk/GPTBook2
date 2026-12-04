#pragma warning disable OPENAI001
using OpenAI.Audio;

string apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
    ?? throw new InvalidOperationException("OPENAI_API_KEY is required.");
string speechModel = "gpt-4o-mini-tts";
string transcriptionModel = "gpt-4o-transcribe";
string speechText = "歡迎來到 GPT-5.6 API 開發入門。這是一段臺灣繁體中文測試語音。";
string projectDirectory = FindProjectDirectory("Chapter38.csproj");
string speechPath = Path.Combine(projectDirectory, "speech.mp3");

string FindProjectDirectory(string projectFile)
{
    foreach (string start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
    {
        DirectoryInfo? directory = new(start);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, projectFile)))
            {
                return directory.FullName;
            }
            directory = directory.Parent;
        }
    }
    throw new DirectoryNotFoundException($"找不到 {projectFile} 所在的專案資料夾。");
}

Console.WriteLine($"tts_model={speechModel}");
Console.WriteLine($"transcription_model={transcriptionModel}");
Console.WriteLine();

AudioClient speechClient = new(speechModel, apiKey);
BinaryData speech = await speechClient.GenerateSpeechAsync(
    speechText,
    GeneratedSpeechVoice.Coral,
    new SpeechGenerationOptions
    {
        Instructions = "請用清楚、穩定、適合臺灣技術教學的語氣朗讀。",
    },
    CancellationToken.None);
await File.WriteAllBytesAsync(speechPath, speech.ToArray());

AudioClient transcriptionClient = new(transcriptionModel, apiKey);
AudioTranscription transcript = await transcriptionClient.TranscribeAudioAsync(
    speechPath,
    new AudioTranscriptionOptions
    {
        Language = "zh",
        Prompt = $"請使用臺灣繁體中文逐字轉錄，不要使用簡體中文。音訊內容可能是：{speechText}",
    });

if (string.IsNullOrWhiteSpace(transcript.Text))
{
    throw new InvalidOperationException("Audio API 沒有回傳轉錄文字。");
}

Console.WriteLine($"created={Path.GetFileName(speechPath)}");
Console.WriteLine("voice_disclosure=此音檔使用 AI 生成語音。");
Console.WriteLine($"transcript={transcript.Text}");
