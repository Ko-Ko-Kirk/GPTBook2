import fs from "fs";
import path from "path";
import readline from "readline";
import { getDocument } from "pdfjs-dist/legacy/build/pdf.mjs";
import OpenAI from "openai";
import { QdrantClient } from "@qdrant/js-client-rest";

const PDF_PATH = process.env.RAG_PDF_PATH || "your-document.pdf";
const COLLECTION = process.env.QDRANT_COLLECTION || "pdf_documents";
const QDRANT_URL = process.env.QDRANT_URL || "http://localhost:6333";
const EMBEDDING_MODEL = process.env.EMBEDDING_MODEL ?? "text-embedding-3-small";
const CHAT_MODEL = process.env.CHAT_MODEL ?? "gpt-5.5";
const VECTOR_SIZE = Number(process.env.VECTOR_SIZE ?? 1536);
const CHUNK_SIZE = 500;
const CHUNK_OVERLAP = 100;
const TOP_K = 3;

const openai = new OpenAI();
const qdrant = new QdrantClient({ url: QDRANT_URL });

async function loadPagesFromPdf(filePath) {
  const data = new Uint8Array(fs.readFileSync(filePath));
  const doc = await getDocument({ data, verbosity: 0 }).promise;
  const pages = [];

  for (let p = 1; p <= doc.numPages; p++) {
    const page = await doc.getPage(p);
    const content = await page.getTextContent();

    let lastY = null;
    let text = "";
    for (const item of content.items) {
      if (lastY === item.transform[5] || lastY === null) {
        text += item.str;
      } else {
        text += `\n${item.str}`;
      }
      lastY = item.transform[5];
    }

    const cleaned = text
      .split("\n")
      .map((line) => line.trim())
      .filter((line) => line.length > 0)
      .join("\n");

    if (cleaned) {
      pages.push({ page: p, text: cleaned });
    }
  }

  return pages;
}

function chunkPages(pages, sourceName) {
  const chunks = [];
  let idx = 0;

  for (const page of pages) {
    let start = 0;
    while (start < page.text.length) {
      const part = page.text.slice(start, start + CHUNK_SIZE);
      if (part.trim()) {
        chunks.push({
          chunk_index: idx,
          source: sourceName,
          page: page.page,
          text: part,
        });
        idx += 1;
      }
      start += CHUNK_SIZE - CHUNK_OVERLAP;
    }
  }

  return chunks;
}

async function recreateCollection() {
  const exists = await qdrant.collectionExists(COLLECTION);
  if (exists.exists) {
    await qdrant.deleteCollection(COLLECTION);
  }

  await qdrant.createCollection(COLLECTION, {
    vectors: { size: VECTOR_SIZE, distance: "Cosine" },
  });
}

async function buildIndex(chunks) {
  const batchSize = 50;
  const vectors = [];
  const texts = chunks.map((c) => c.text);

  for (let i = 0; i < texts.length; i += batchSize) {
    const batch = texts.slice(i, i + batchSize);
    const resp = await openai.embeddings.create({ model: EMBEDDING_MODEL, input: batch });
    vectors.push(...resp.data.map((d) => d.embedding));
    console.log(`Embedding 進度：${Math.min(i + batchSize, texts.length)}/${texts.length}`);
  }

  const points = chunks.map((c, i) => ({
    id: i + 1,
    vector: vectors[i],
    payload: {
      source: c.source,
      page: c.page,
      chunk_index: c.chunk_index,
      text: c.text,
    },
  }));

  await qdrant.upsert(COLLECTION, { wait: true, points });
  console.log(`已建立索引，共 ${points.length} 筆 chunk`);
}

async function retrieve(query, topK = TOP_K) {
  const qVec = (await openai.embeddings.create({ model: EMBEDDING_MODEL, input: query })).data[0].embedding;
  const result = await qdrant.query(COLLECTION, {
    query: qVec,
    limit: topK,
    with_payload: true,
  });

  return result.points.map((p) => ({
    score: p.score,
    source: p.payload.source,
    page: p.payload.page,
    text: p.payload.text,
  }));
}

async function ask(query, topK = TOP_K) {
  const refs = await retrieve(query, topK);
  const context = refs
    .map((r, i) => `[參考資料 ${i + 1}] 來源：${r.source}, 第 ${r.page} 頁\n${r.text}`)
    .join("\n\n");

  const systemPrompt =
    "你是一個專業的文件問答助理。請遵守：\n" +
    "1. 嚴格根據參考資料回答，不要使用外部知識。\n" +
    "2. 每個關鍵事實都要標註來源，格式：[檔名, 第 X 頁]。\n" +
    "3. 若資料不足，回答：根據提供的資料，我無法回答這個問題。\n" +
    "4. 請用繁體中文回答。\n" +
    "5. 結尾列出「參考來源」。";

  const userPrompt = `以下是檢索到的參考資料：\n\n${context}\n\n請回答問題：\n${query}`;

  const resp = await openai.responses.create({
    model: CHAT_MODEL,
    instructions: systemPrompt,
    input: userPrompt,
  });

  return resp.output_text || "";
}

async function main() {
  if (!fs.existsSync(PDF_PATH)) {
    console.log(`找不到檔案：${PDF_PATH}`);
    console.log("請設定 RAG_PDF_PATH 環境變數。");
    return;
  }

  const source = path.basename(PDF_PATH);
  const pages = await loadPagesFromPdf(PDF_PATH);
  const chunks = chunkPages(pages, source);

  console.log(`頁數：${pages.length}`);
  console.log(`切塊數：${chunks.length}`);
  await recreateCollection();
  await buildIndex(chunks);

  const rl = readline.createInterface({ input: process.stdin, output: process.stdout });
  let closed = false;
  rl.on("close", () => {
    closed = true;
  });

  const askLoop = () => {
    if (closed) return;
    rl.question("請輸入問題：", async (q) => {
      const query = q.trim();
      if (!query) {
        if (!closed) askLoop();
        return;
      }
      if (query.toLowerCase() === "quit") {
        rl.close();
        return;
      }

      console.log("\n思考中...\n");
      try {
        const answer = await ask(query);
        console.log(answer);
      } catch (err) {
        console.error(err.message);
      }
      console.log("-".repeat(60));
      if (!closed) askLoop();
    });
  };

  console.log("\nRAG 系統就緒，輸入 quit 可離開。\n");
  askLoop();
}

main().catch((err) => console.error(err));
