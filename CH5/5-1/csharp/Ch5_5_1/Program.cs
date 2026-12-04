using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

var apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
if (string.IsNullOrWhiteSpace(apiKey))
{
    Console.WriteLine("Please set OPENAI_API_KEY.");
    return;
}

// OpenAI 直接走 HTTP API（不使用 SDK，原因見書中 5-1 的小知識框）
using var openAiHttp = new HttpClient { BaseAddress = new Uri(Environment.GetEnvironmentVariable("OPENAI_BASE_URL") ?? "https://api.openai.com/v1/") };
openAiHttp.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

var embeddingModel = Environment.GetEnvironmentVariable("EMBEDDING_MODEL") ?? "text-embedding-3-small";
var mode = args.FirstOrDefault()?.ToLowerInvariant() ?? "example1";

if (mode == "example1")
{
    var resp = await openAiHttp.PostAsJsonAsync("embeddings",
        new { model = embeddingModel, input = "台北今天天氣很好，適合出門走走" });
    resp.EnsureSuccessStatusCode();

    var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
    var embedding = json.GetProperty("data")[0].GetProperty("embedding")
        .EnumerateArray().Select(v => v.GetSingle()).ToArray();
    var totalTokens = json.GetProperty("usage").GetProperty("total_tokens").GetInt32();

    Console.WriteLine($"向量維度：{embedding.Length}");
    Console.WriteLine($"前 10 個數值：[{string.Join(", ", embedding.Take(10))}]");
    Console.WriteLine($"使用的 Token 數：{totalTokens}");
    return;
}

if (mode == "example2")
{
    var pairs = new (string A, string B, string Label)[]
    {
        ("台北天氣如何", "台北今天會下雨嗎", "同義句"),
        ("我想學 Python", "Python 入門教學推薦", "高度相關"),
        ("今天午餐吃什麼", "明天股市會漲嗎", "完全無關"),
        ("蘋果很好吃", "蘋果股價大漲", "字同義不同"),
    };

    foreach (var (a, b, label) in pairs)
    {
        var embA = await EmbedAsync(a);
        var embB = await EmbedAsync(b);
        var score = CosineSimilarity(embA, embB);

        Console.WriteLine($"[{label}] {a} vs {b}");
        Console.WriteLine($"  Cosine Similarity: {score:F4}\n");
    }

    return;
}

Console.WriteLine("Usage: dotnet run -- example1|example2");

async Task<float[]> EmbedAsync(string text)
{
    var resp = await openAiHttp.PostAsJsonAsync("embeddings",
        new { model = embeddingModel, input = text });
    resp.EnsureSuccessStatusCode();

    var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
    return json.GetProperty("data")[0].GetProperty("embedding")
        .EnumerateArray().Select(v => v.GetSingle()).ToArray();
}

static double CosineSimilarity(float[] a, float[] b)
{
    double dot = 0;
    double normA = 0;
    double normB = 0;

    for (int i = 0; i < a.Length; i++)
    {
        dot += a[i] * b[i];
        normA += a[i] * a[i];
        normB += b[i] * b[i];
    }

    return dot / (Math.Sqrt(normA) * Math.Sqrt(normB));
}
