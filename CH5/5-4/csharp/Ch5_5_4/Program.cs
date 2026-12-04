using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;

var apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
if (string.IsNullOrWhiteSpace(apiKey))
{
    Console.WriteLine("請先設定 OPENAI_API_KEY。");
    return;
}

var pdfPath = Environment.GetEnvironmentVariable("RAG_PDF_PATH") ?? "your-document.pdf";
if (!File.Exists(pdfPath))
{
    Console.WriteLine($"找不到檔案：{pdfPath}");
    Console.WriteLine("請先設定 RAG_PDF_PATH 環境變數。");
    return;
}

const string QdrantUrl = "http://localhost:6333";
const string Collection = "pdf_documents";
const int ChunkSize = 500;
const int ChunkOverlap = 100;
const int TopK = 3;

var EmbeddingModel = Environment.GetEnvironmentVariable("EMBEDDING_MODEL") ?? "text-embedding-3-small";
var LlmModel = Environment.GetEnvironmentVariable("CHAT_MODEL") ?? "gpt-5.5";

// OpenAI 直接走 HTTP API（不使用 SDK，原因見書中 5-1 的小知識框）
var openAiHttp = new HttpClient { BaseAddress = new Uri(Environment.GetEnvironmentVariable("OPENAI_BASE_URL") ?? "https://api.openai.com/v1/") };
openAiHttp.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

var http = new HttpClient { BaseAddress = new Uri(QdrantUrl) };
var vectorSize = int.Parse(Environment.GetEnvironmentVariable("VECTOR_SIZE") ?? "1536");

var pages = LoadPdf(pdfPath);
var chunks = ChunkPages(pages, Path.GetFileName(pdfPath));

Console.WriteLine($"頁數：{pages.Count}");
Console.WriteLine($"切塊數：{chunks.Count}");

await RecreateCollectionAsync();
await BuildIndexAsync(chunks);

Console.WriteLine("\nRAG 系統就緒，輸入 quit 可離開。\n");

while (true)
{
    Console.Write("請輸入問題：");
    var q = Console.ReadLine()?.Trim();
    if (string.IsNullOrWhiteSpace(q)) continue;
    if (q.Equals("quit", StringComparison.OrdinalIgnoreCase)) break;

    Console.WriteLine("\n思考中...\n");
    var answer = await AskAsync(q);
    Console.WriteLine(answer);
    Console.WriteLine(new string('-', 60));
}

List<(int Page, string Text)> LoadPdf(string path)
{
    var result = new List<(int, string)>();

    using var reader = new PdfReader(path);
    using var doc = new PdfDocument(reader);

    for (int p = 1; p <= doc.GetNumberOfPages(); p++)
    {
        var text = PdfTextExtractor.GetTextFromPage(doc.GetPage(p));
        if (string.IsNullOrWhiteSpace(text)) continue;

        var cleaned = string.Join(
            "\n",
            text.Split('\n').Select(x => x.Trim()).Where(x => !string.IsNullOrEmpty(x))
        );

        if (!string.IsNullOrWhiteSpace(cleaned))
        {
            result.Add((p, cleaned));
        }
    }

    return result;
}

List<ChunkItem> ChunkPages(List<(int Page, string Text)> pagesData, string source)
{
    var list = new List<ChunkItem>();
    int idx = 0;

    foreach (var (page, text) in pagesData)
    {
        int start = 0;
        while (start < text.Length)
        {
            int end = Math.Min(start + ChunkSize, text.Length);
            var part = text[start..end];
            if (!string.IsNullOrWhiteSpace(part))
            {
                list.Add(new ChunkItem(idx, source, page, part));
                idx++;
            }
            start += ChunkSize - ChunkOverlap;
        }
    }

    return list;
}

async Task RecreateCollectionAsync()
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

    var createBody = new
    {
        vectors = new
        {
            size = vectorSize,
            distance = "Cosine"
        }
    };

    var createResp = await http.PutAsJsonAsync($"/collections/{Collection}", createBody);
    if (!createResp.IsSuccessStatusCode && (int)createResp.StatusCode != 409)
    {
        createResp.EnsureSuccessStatusCode();
    }

    for (int i = 0; i < 20; i++)
    {
        var checkResp = await http.GetAsync($"/collections/{Collection}");
        if (checkResp.IsSuccessStatusCode) return;
        await Task.Delay(250);
    }

    throw new Exception($"Collection {Collection} was not ready in time.");
}

async Task BuildIndexAsync(List<ChunkItem> items)
{
    var vectors = new List<float[]>();

    for (int i = 0; i < items.Count; i++)
    {
        vectors.Add(await EmbedAsync(items[i].Text));
        if ((i + 1) % 10 == 0 || i == items.Count - 1)
        {
            Console.WriteLine($"Embedding 進度：{i + 1}/{items.Count}");
        }
    }

    var points = items.Select((c, i) => new
    {
        id = i + 1,
        vector = vectors[i],
        payload = new
        {
            source = c.Source,
            page = c.Page,
            chunk_index = c.ChunkIndex,
            text = c.Text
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

    Console.WriteLine($"已建立索引，共 {points.Length} 筆 chunk");
}

async Task<List<RefItem>> RetrieveAsync(string query, int topK = TopK)
{
    var qVec = await EmbedAsync(query);

    var body = new
    {
        vector = qVec,
        limit = topK,
        with_payload = true
    };

    var resp = await http.PostAsJsonAsync($"/collections/{Collection}/points/search", body);
    resp.EnsureSuccessStatusCode();
    var json = await resp.Content.ReadFromJsonAsync<JsonElement>();

    var result = new List<RefItem>();
    foreach (var p in json.GetProperty("result").EnumerateArray())
    {
        var payload = p.GetProperty("payload");
        result.Add(
            new RefItem(
                p.GetProperty("score").GetDouble(),
                payload.GetProperty("source").GetString() ?? "unknown",
                payload.GetProperty("page").GetInt32(),
                payload.GetProperty("text").GetString() ?? ""
            )
        );
    }

    return result;
}

async Task<string> AskAsync(string query)
{
    var refs = await RetrieveAsync(query);

    var context = string.Join(
        "\n\n",
        refs.Select((r, i) => $"[參考資料 {i + 1}] 來源：{r.Source}, 第 {r.Page} 頁\n{r.Text}")
    );

    var systemPrompt =
        "你是一個專業的文件問答助理。請遵守：\n" +
        "1. 嚴格根據參考資料回答，不要使用外部知識。\n" +
        "2. 每個關鍵事實都要標註來源，格式：[檔名, 第 X 頁]。\n" +
        "3. 若資料不足，回答：根據提供的資料，我無法回答這個問題。\n" +
        "4. 請用繁體中文回答。\n" +
        "5. 結尾列出「參考來源」。";

    var userPrompt = $"以下是檢索到的參考資料：\n\n{context}\n\n請回答問題：\n{query}";

    var resp = await openAiHttp.PostAsJsonAsync("responses",
        new { model = LlmModel, instructions = systemPrompt, input = userPrompt });
    resp.EnsureSuccessStatusCode();

    var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
    foreach (var item in json.GetProperty("output").EnumerateArray())
    {
        if (item.GetProperty("type").GetString() == "message")
            return item.GetProperty("content")[0].GetProperty("text").GetString() ?? "";
    }
    return "";
}

async Task<float[]> EmbedAsync(string text)
{
    var resp = await openAiHttp.PostAsJsonAsync("embeddings",
        new { model = EmbeddingModel, input = text });
    resp.EnsureSuccessStatusCode();

    var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
    return json.GetProperty("data")[0].GetProperty("embedding")
        .EnumerateArray().Select(v => v.GetSingle()).ToArray();
}

record ChunkItem(int ChunkIndex, string Source, int Page, string Text);
record RefItem(double Score, string Source, int Page, string Text);
