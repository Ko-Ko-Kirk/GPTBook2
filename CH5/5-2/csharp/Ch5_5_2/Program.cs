using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

var apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
if (string.IsNullOrWhiteSpace(apiKey))
{
    Console.WriteLine("Please set OPENAI_API_KEY.");
    return;
}

const string QdrantUrl = "http://localhost:6333";
const string Collection = "my_articles";

// OpenAI 直接走 HTTP API（不使用 SDK，原因見書中 5-1 的小知識框）
var openAiHttp = new HttpClient { BaseAddress = new Uri(Environment.GetEnvironmentVariable("OPENAI_BASE_URL") ?? "https://api.openai.com/v1/") };
openAiHttp.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

var http = new HttpClient { BaseAddress = new Uri(QdrantUrl) };
var embeddingModel = Environment.GetEnvironmentVariable("EMBEDDING_MODEL") ?? "text-embedding-3-small";
var vectorSize = int.Parse(Environment.GetEnvironmentVariable("VECTOR_SIZE") ?? "1536");

await EnsureCollectionAsync();
await UpsertDataAsync();
await QueryAsync();

async Task EnsureCollectionAsync()
{
    var existsResp = await http.GetAsync($"/collections/{Collection}/exists");
    existsResp.EnsureSuccessStatusCode();
    var existsJson = await existsResp.Content.ReadFromJsonAsync<JsonElement>();
    var exists = existsJson.GetProperty("result").GetProperty("exists").GetBoolean();

    if (exists)
    {
        var delResp = await http.DeleteAsync($"/collections/{Collection}");
        delResp.EnsureSuccessStatusCode();
    }

    var body = new
    {
        vectors = new
        {
            size = vectorSize,
            distance = "Cosine"
        }
    };

    var createResp = await http.PutAsJsonAsync($"/collections/{Collection}", body);
    createResp.EnsureSuccessStatusCode();

    // Qdrant collection creation is fast but not always immediately queryable.
    // Poll until the collection endpoint is available.
    for (int i = 0; i < 20; i++)
    {
        var checkResp = await http.GetAsync($"/collections/{Collection}");
        if (checkResp.IsSuccessStatusCode) return;
        await Task.Delay(250);
    }

    throw new Exception($"Collection {Collection} was not ready in time.");
}

async Task UpsertDataAsync()
{
    var items = new (int Id, string Text, string Category, int Year)[]
    {
        (1, "GPT-5 在推理與程式能力上有顯著提升。", "科技", 2025),
        (2, "永康街有許多知名台灣小吃。", "美食", 2024),
        (3, "向量資料庫能快速執行近似最近鄰搜尋。", "科技", 2025),
    };

    var vectors = new List<float[]>();
    foreach (var item in items)
    {
        vectors.Add(await EmbedAsync(item.Text));
    }

    var points = items.Select((it, i) => new
    {
        id = it.Id,
        vector = vectors[i],
        payload = new
        {
            text = it.Text,
            category = it.Category,
            year = it.Year
        }
    }).ToArray();

    HttpResponseMessage? upsertResp = null;
    for (int i = 0; i < 5; i++)
    {
        upsertResp = await http.PutAsJsonAsync($"/collections/{Collection}/points", new { points, wait = true });
        if (upsertResp.IsSuccessStatusCode) break;
        if ((int)upsertResp.StatusCode != 404) break;
        await Task.Delay(300);
    }
    upsertResp!.EnsureSuccessStatusCode();
}

async Task QueryAsync()
{
    var queryVec = await EmbedAsync("AI 模型最近有什麼進展？");

    var searchBody = new
    {
        vector = queryVec,
        limit = 3,
        with_payload = true
    };

    var searchResp = await http.PostAsJsonAsync($"/collections/{Collection}/points/search", searchBody);
    searchResp.EnsureSuccessStatusCode();
    var searchJson = await searchResp.Content.ReadFromJsonAsync<JsonElement>();

    Console.WriteLine("查詢：AI 模型最近有什麼進展？");
    foreach (var p in searchJson.GetProperty("result").EnumerateArray().Select((v, i) => (Value: v, Index: i + 1)))
    {
        var score = p.Value.GetProperty("score").GetDouble();
        var payload = p.Value.GetProperty("payload");
        var text = payload.GetProperty("text").GetString();
        var category = payload.GetProperty("category").GetString();
        var year = payload.GetProperty("year").GetInt32();
        Console.WriteLine($"第 {p.Index} 名 | score={score:F4}");
        Console.WriteLine($"  類別：{category}｜年份：{year}");
        Console.WriteLine($"  內容：{text}");
    }

    var filterBody = new
    {
        vector = queryVec,
        limit = 3,
        with_payload = true,
        filter = new
        {
            must = new object[]
            {
                new
                {
                    key = "category",
                    match = new { value = "科技" }
                }
            }
        }
    };

    var filterResp = await http.PostAsJsonAsync($"/collections/{Collection}/points/search", filterBody);
    filterResp.EnsureSuccessStatusCode();
    var filterJson = await filterResp.Content.ReadFromJsonAsync<JsonElement>();

    Console.WriteLine("\n只看科技類：");
    foreach (var p in filterJson.GetProperty("result").EnumerateArray().Select((v, i) => (Value: v, Index: i + 1)))
    {
        var score = p.Value.GetProperty("score").GetDouble();
        var text = p.Value.GetProperty("payload").GetProperty("text").GetString();
        Console.WriteLine($"第 {p.Index} 名 | score={score:F4} | {text}");
    }
}

async Task<float[]> EmbedAsync(string text)
{
    var resp = await openAiHttp.PostAsJsonAsync("embeddings",
        new { model = embeddingModel, input = text });
    resp.EnsureSuccessStatusCode();

    var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
    return json.GetProperty("data")[0].GetProperty("embedding")
        .EnumerateArray().Select(v => v.GetSingle()).ToArray();
}
