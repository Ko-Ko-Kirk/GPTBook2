# AI Summary Tool

這是第 7-5 節的 FastAPI 第一版範例。`POST /summarize` 接收 1 至 10,000 個 Python 字元的 `text`，並回傳 `summary` 與 `input_characters`。

## 安裝與測試

```bash
uv sync
uv run pytest -q
```

單元測試使用 fake summarizer，不會呼叫 OpenAI API。測試也會確認空白輸入與超過 10,000 字元的內容都回傳 422；即使沒有設定 API key，無效 request 仍會先依輸入契約回傳 422。

缺少 API key 時，API 會回傳 503；實際摘要階段的非預期上游失敗則回傳一般化的 502，不會把 SDK 例外內容直接交給使用者。

## 設定 API key

macOS 或 Linux：

```bash
export OPENAI_API_KEY="<YOUR_OPENAI_API_KEY>"
```

Windows PowerShell：

```powershell
$env:OPENAI_API_KEY="<YOUR_OPENAI_API_KEY>"
```

## 啟動與真實驗證

```bash
uv run uvicorn app:app --reload
```

啟動後可在 `http://127.0.0.1:8000/docs` 操作 API。Swagger 與 smoke test 預設呼叫 `gpt-5.6-luna`；若設定 `OPENAI_MODEL` 就會改用指定模型，兩者都會消耗 API 額度。

只有在明確需要真實模型驗證時，才另外執行獨立 smoke test：

```bash
uv run python -m scripts.smoke_openai
```

smoke test 需要已設定 `OPENAI_API_KEY`，會呼叫真實 OpenAI API 並消耗 API 額度；一般單元測試不會執行它。
