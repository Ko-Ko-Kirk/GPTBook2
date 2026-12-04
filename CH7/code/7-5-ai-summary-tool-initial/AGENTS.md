# AI Summary Tool 專案規則

- 安裝依賴使用 `uv sync`。
- 修改 API 行為後執行 `uv run pytest -q`。
- 不可硬編碼 `OPENAI_API_KEY`，也不可提交 `.env`。
- 若 `/summarize` 的 request 或 response 改變，同一次修改必須同步更新測試與 README。
- 單元測試使用 fake summarizer，不可呼叫真實 OpenAI API。
