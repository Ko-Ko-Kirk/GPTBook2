# AI Summary Tool

這是第 7-6 節修改後的 FastAPI 範例。`POST /summarize` 接收 1 至 10,000 個 Python 字元的 `text`，並回傳摘要、原始字元數與估算詞數。

## 環境

- Python 3.12 或以上
- uv
- 真實呼叫需要 `OPENAI_API_KEY`

## 安裝與測試

```bash
uv sync
uv run pytest -q
```

單元測試使用 fake summarizer，不會呼叫 OpenAI API，也不會消耗 API 額度。測試也會確認空白輸入與超過 10,000 字元的內容都回傳 422；即使沒有設定 API key，無效 request 仍會先依輸入契約回傳 422。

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

不要將真實 key 寫進 `app.py`、README、測試、截圖或 Git commit。

## 啟動

```bash
uv run uvicorn app:app --reload
```

開啟 `http://127.0.0.1:8000/docs`，展開 `POST /summarize` 便可送出手動測試。此步驟會呼叫真實 OpenAI API。

## 真實 smoke test

```bash
uv run python -m scripts.smoke_openai
```

這是人工觸發的整合檢查，預設使用 `gpt-5.6-luna`；若設定 `OPENAI_MODEL` 就會改用指定模型。它會消耗 API 額度，不屬於日常單元測試。

## response 欄位

- `summary`：OpenAI 模型產生的臺灣繁體中文摘要。
- `input_characters`：Python `len(text)` 的結果，包含空白與標點。
- `estimated_word_count`：Unicode 17.0 中本範例列出的基本漢字、CJK 相容漢字與 Supplement，以及 Extension A 至 J block，每個符合範圍的碼位算一個；連續 ASCII 英文字母或數字字串算一個，標點不計。這是教學用估算值，不是自然語言學的精確分詞結果，而且連續範圍內尚未指派的碼位也可能被計入。
