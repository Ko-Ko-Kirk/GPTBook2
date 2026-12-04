# 7-9 自動化範例

這個目錄包含兩組範例：

- `.codex/hooks.json` 與 `.codex/hooks/pre_tool_use_secret_guard.py`：在部分 Bash 與檔案修改工具呼叫前檢查常見 secret 形式。
- `.github/workflows/codex-readonly-review.yml`：使用固定到完整 commit SHA 的 `openai/codex-action` 進行唯讀 PR review，再由下一個 job 將結果儲存為 artifact。

Hook 不是完整安全邊界。目前 `PreToolUse` 可以看到 Bash、`apply_patch`、MCP 與多數本機 function tools，但是 Hosted WebSearch 不走這條 Hook 路徑，少數特殊工具也可以不走預設 Hook path；正式環境仍需要 secret scanner、sandbox、最小權限、branch protection 與 CI 政策。

這份 Hook 指令適用於已安裝 Git 與 `/usr/bin/python3` 的 macOS／Linux Git repository。Windows 請依實際 Python 路徑設定官方支援的 `commandWindows`，不要直接照搬這條 POSIX 指令。

先建立固定的測試環境，再測試 Hook 與 workflow 的核心安全設定：

```bash
uv sync --dev
uv run pytest -q
```

Workflow 把固定提示直接寫在 workflow 中，不讀取 PR checkout 內可被修改的 `prompt-file`，並用事件提供的 base/head SHA 限定 diff。`review` job 只處理同一個 repository 的 PR，fork PR 會跳過，避免依賴 GitHub 預設不會提供給 fork 的 repository secret。這些設定只減少部分 prompt injection 與 secret 風險；`pull_request` workflow 本身不是絕對的信任邊界，仍要以 branch protection、CODEOWNERS 與觸發者政策保護。Codex 是 `review` job 的最後一步；artifact 上傳位於新的 `publish` job，因此會在另一台 runner 上執行。

三個 Action 都固定到本次驗證過的完整 commit SHA，Codex CLI 與 Responses API proxy 也固定為已在 npm 驗證存在的 `0.144.5`，review 模型明確使用 `gpt-5.6-luna`。請用 Dependabot 或定期稽核提出升級，核對標籤對應的新 SHA、CLI／proxy 套件與 release notes 後再合併，不要退回浮動的 `@v1`、`@v4` 或 `@v5`。
