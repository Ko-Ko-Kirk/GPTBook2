# 5-4 Python（完整 RAG）

## 前置需求

- Qdrant 已啟動，預設位址為 `http://localhost:6333`
- 已設定 `OPENAI_API_KEY`
- 已設定 `RAG_PDF_PATH` 指向要索引的 PDF 檔案

## 執行方式

```bash
uv sync
$env:RAG_PDF_PATH="D:/path/to/your.pdf"   # PowerShell
uv run python src/rag_app.py
```

啟動後會先建立索引，再進入互動式問答模式。輸入 `quit` 可離開。
