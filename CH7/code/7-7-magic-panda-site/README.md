# 大魔術熊貓工程公司官網

這是第七章 Sites 小節使用的完整範例，採用 Next.js、vinext 與 OpenAI Sites 的標準專案結構。

## 環境需求

- Node.js `>=22.13.0`

## 本機執行

```bash
npm install
npm run dev
```

開啟終端機顯示的 Local 網址，即可預覽桌機與手機版網站。

## 驗證

```bash
npm test
npm run lint
```

`npm test` 會先完成 Sites 相容建置，再驗證繁體中文、首頁資訊、主圖與範本清理結果。

## 主要檔案

- `app/HomePage.tsx`：首頁內容與服務切換互動。
- `app/globals.css`：桌機、平板與手機版面。
- `public/panda-engineer-hero.png`：首屏主圖。
- `public/og.png`：社群預覽圖。
- `.openai/hosting.json`：本機專案與 Sites 專案的連結設定。

正式發布由 Codex Desktop 的 Sites 功能保存版本與部署；敏感環境變數應設定在 Sites 專案中，不要寫入原始碼或 `.openai/hosting.json`。
