# 5-4 Node.js（完整 RAG）

## 前置需求

- Qdrant 已啟動，預設位址為 `http://localhost:6333`
- 已設定 `OPENAI_API_KEY`
- 已設定 `RAG_PDF_PATH` 指向要索引的 PDF 檔案

## 執行方式

```bash
npm install
$env:RAG_PDF_PATH="D:/path/to/your.pdf"   # PowerShell
npm run start
```

此版本會逐頁擷取 PDF 文字後再切塊，因此引用頁碼會對應到實際頁次。輸入 `quit` 可離開。
