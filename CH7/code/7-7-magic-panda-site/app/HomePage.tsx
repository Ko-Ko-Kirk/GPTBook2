"use client";

import Image from "next/image";
import { useState } from "react";

const services = [
  {
    id: "ai",
    label: "AI 應用",
    number: "01",
    title: "讓 AI 進入真正的工作流程",
    description:
      "從知識檢索、內容生成到多步驟代理，我們先釐清資料來源與人工審核點，再打造可被團隊採用的工具。",
    items: ["企業知識助手", "Agent 工作流程", "模型與提示詞評測"],
  },
  {
    id: "automation",
    label: "流程自動化",
    number: "02",
    title: "把重複操作改造成穩定流程",
    description:
      "串接表單、試算表、郵件與既有 API，保留例外處理與操作紀錄，減少複製貼上造成的遺漏。",
    items: ["跨系統資料同步", "審核與通知流程", "排程與異常告警"],
  },
  {
    id: "product",
    label: "網站與產品",
    number: "03",
    title: "從需求到上線，交付完整產品",
    description:
      "以可操作原型確認方向，再完成前端、後端、權限與部署，讓網站不只好看，也能持續維護。",
    items: ["產品原型與介面", "前後端工程", "雲端部署與監測"],
  },
  {
    id: "qa",
    label: "工程驗收",
    number: "04",
    title: "用證據確認系統真的可以交付",
    description:
      "從自動測試、瀏覽器實測到安全設定檢查，逐項記錄結果，讓團隊知道完成了什麼、還有哪些風險。",
    items: ["自動化與回歸測試", "效能與可用性檢查", "交付文件與操作手冊"],
  },
] as const;

const examples = [
  {
    category: "AI 應用示範",
    title: "製造業報價助手",
    description: "整理規格、歷史報價與審核規則，先產生可追溯的報價草稿，再交由業務確認。",
    result: "資料有來源，決策有人把關",
  },
  {
    category: "流程自動化示範",
    title: "跨部門請購流程",
    description: "將申請、補件、核准與通知串成單一流程，讓每一筆請購都能查到目前狀態。",
    result: "少一次追問，多一份紀錄",
  },
  {
    category: "網站產品示範",
    title: "現場維修工作台",
    description: "讓工程師用手機查設備、記錄異常並回傳照片，管理端則即時掌握處理進度。",
    result: "同一套資料，支援現場與後台",
  },
];

const process = [
  ["01", "釐清", "確認目標、使用者與不能失敗的情境。"],
  ["02", "原型", "先做能操作的版本，提早排除理解落差。"],
  ["03", "實作", "以短週期交付，每次都留下可檢查成果。"],
  ["04", "驗收", "測試、文件與部署一併完成，再正式交接。"],
];

export function HomePage() {
  const [activeService, setActiveService] = useState(services[0]);

  return (
    <main>
      <header className="site-header">
        <a className="brand" href="#top" aria-label="回到首頁">
          <span className="brand-mark" aria-hidden="true">熊</span>
          <span>大魔術熊貓工程公司</span>
        </a>
        <nav className="desktop-nav" aria-label="主要導覽">
          <a href="#services">服務項目</a>
          <a href="#work">實作方向</a>
          <a href="#process">合作流程</a>
          <a className="nav-contact" href="#contact">聯絡我們</a>
        </nav>
        <details className="mobile-nav">
          <summary aria-label="開啟導覽選單"><span aria-hidden="true">☰</span></summary>
          <nav aria-label="行動版導覽">
            <a href="#services">服務項目</a>
            <a href="#work">實作方向</a>
            <a href="#process">合作流程</a>
            <a href="#contact">聯絡我們</a>
          </nav>
        </details>
      </header>

      <section className="hero" id="top">
        <Image
          className="hero-image"
          src="/panda-engineer-hero.png"
          alt="熊貓工程師在明亮工作室檢查工程圖與設備"
          fill
          priority
          sizes="100vw"
          unoptimized
        />
        <div className="hero-scrim" aria-hidden="true" />
        <div className="hero-content">
          <p className="eyebrow">MAGIC PANDA ENGINEERING</p>
          <h1>大魔術熊貓<br />工程公司</h1>
          <p className="hero-lead">把複雜工程，變成看得見的成果。</p>
          <p className="hero-copy">
            我們協助團隊打造 AI 應用、流程自動化與網站產品，從需求、實作到驗收都留下清楚證據。
          </p>
          <div className="hero-actions">
            <a className="button primary" href="#services">查看服務 <span aria-hidden="true">↓</span></a>
            <a className="button secondary" href="mailto:hello@magicpanda.engineering">預約工程諮詢 <span aria-hidden="true">↗</span></a>
          </div>
        </div>
        <div className="delivery-strip" aria-label="交付原則">
          <div><strong>一個窗口</strong><span>需求與進度清楚對齊</span></div>
          <div><strong>短週期驗證</strong><span>每次都有可操作成果</span></div>
          <div><strong>文件隨案</strong><span>系統與知識一起交付</span></div>
        </div>
      </section>

      <section className="section services" id="services">
        <div className="section-heading">
          <p className="section-kicker">SERVICES / 服務項目</p>
          <h2>工程不是堆功能，<br />而是解決工作上的阻力。</h2>
          <p>選擇一個方向，看看我們會如何把模糊需求整理成可驗收的工作。</p>
        </div>
        <div className="service-tabs" role="tablist" aria-label="服務類型">
          {services.map((service) => (
            <button
              className={activeService.id === service.id ? "active" : ""}
              key={service.id}
              onClick={() => setActiveService(service)}
              role="tab"
              aria-selected={activeService.id === service.id}
              aria-controls="service-panel"
              type="button"
            >
              <span>{service.number}</span>{service.label}
            </button>
          ))}
        </div>
        <div className="service-panel" id="service-panel" role="tabpanel" aria-live="polite">
          <div>
            <p className="panel-number">{activeService.number}</p>
            <h3>{activeService.title}</h3>
          </div>
          <div>
            <p className="panel-description">{activeService.description}</p>
            <ul>
              {activeService.items.map((item) => <li key={item}>{item}</li>)}
            </ul>
          </div>
        </div>
      </section>

      <section className="section work" id="work">
        <div className="section-heading horizontal">
          <div>
            <p className="section-kicker">POSSIBILITIES / 實作方向</p>
            <h2>從真實情境開始，<br />讓技術有落點。</h2>
          </div>
          <p>下面是三種示範方向。每個專案都會依資料、風險與團隊習慣重新設計，不套用同一份答案。</p>
        </div>
        <div className="example-grid">
          {examples.map((example, index) => (
            <article className="example-card" key={example.title}>
              <div className={`case-visual case-${index + 1}`} aria-hidden="true">
                <span>{String(index + 1).padStart(2, "0")}</span>
                <div className="case-lines"><i /><i /><i /></div>
              </div>
              <p className="case-category">{example.category}</p>
              <h3>{example.title}</h3>
              <p>{example.description}</p>
              <strong>{example.result}</strong>
            </article>
          ))}
        </div>
      </section>

      <section className="section process" id="process">
        <div className="section-heading horizontal">
          <div>
            <p className="section-kicker">PROCESS / 合作流程</p>
            <h2>四個步驟，<br />把風險提早看見。</h2>
          </div>
          <p>我們不等到最後一天才展示成果。每個階段都能檢查、討論，也能決定下一步。</p>
        </div>
        <ol className="process-list">
          {process.map(([number, title, description]) => (
            <li key={number}>
              <span>{number}</span>
              <h3>{title}</h3>
              <p>{description}</p>
            </li>
          ))}
        </ol>
      </section>

      <section className="contact" id="contact">
        <div>
          <p className="section-kicker">START A PROJECT / 開始合作</p>
          <h2>有一個卡住很久的工程問題嗎？</h2>
          <p>告訴我們目前流程、期待成果與時程，我們會先協助釐清適合的起點。</p>
        </div>
        <a className="button contact-button" href="mailto:hello@magicpanda.engineering">
          hello@magicpanda.engineering <span aria-hidden="true">↗</span>
        </a>
      </section>

      <footer>
        <a className="brand footer-brand" href="#top">
          <span className="brand-mark" aria-hidden="true">熊</span>
          <span>大魔術熊貓工程公司</span>
        </a>
        <p>AI 應用 · 流程自動化 · 網站產品 · 工程驗收</p>
        <p>© 2026 Magic Panda Engineering</p>
      </footer>
    </main>
  );
}
