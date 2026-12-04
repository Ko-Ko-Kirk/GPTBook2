# 5-4 C#（完整 RAG）

## 前置需求

- Qdrant 已啟動，預設位址為 `http://localhost:6333`
- 已設定 `OPENAI_API_KEY`
- 已設定 `RAG_PDF_PATH` 指向要索引的 PDF 檔案

## 執行方式

```bash
cd Ch5_5_4
dotnet restore
dotnet run
```

此版本不使用任何 SDK，OpenAI 與 Qdrant 均以 `HttpClient` 直接呼叫 REST API（原因見書中 5-1 的小知識框），但整體流程與書稿說明一致：逐頁讀 PDF、切塊、建立向量索引、檢索後再交給 GPT-5.5 回答。輸入 `quit` 可離開。
