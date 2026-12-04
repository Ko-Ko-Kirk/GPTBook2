import OpenAI from "openai";
import { QdrantClient } from "@qdrant/js-client-rest";

const EMBEDDING_MODEL = process.env.EMBEDDING_MODEL ?? "text-embedding-3-small";
const VECTOR_SIZE = Number(process.env.VECTOR_SIZE ?? 1536);

const qdrant = new QdrantClient({ url: "http://localhost:6333" });
const openai = new OpenAI();
const collection = "my_articles";

async function ensureCollection() {
  const exists = await qdrant.collectionExists(collection);
  if (exists.exists) {
    await qdrant.deleteCollection(collection);
  }

  await qdrant.createCollection(collection, {
    vectors: { size: VECTOR_SIZE, distance: "Cosine" },
  });
}

async function upsertData() {
  const articles = [
    { id: 1, text: "GPT-5 在推理與程式能力上有顯著提升。", category: "科技", year: 2025 },
    { id: 2, text: "永康街有許多知名台灣小吃。", category: "美食", year: 2024 },
    { id: 3, text: "向量資料庫能快速執行近似最近鄰搜尋。", category: "科技", year: 2025 },
  ];

  const emb = await openai.embeddings.create({
    model: EMBEDDING_MODEL,
    input: articles.map((a) => a.text),
  });

  const points = articles.map((a, i) => ({
    id: a.id,
    vector: emb.data[i].embedding,
    payload: {
      text: a.text,
      category: a.category,
      year: a.year,
    },
  }));

  await qdrant.upsert(collection, {
    wait: true,
    points,
  });
}

async function runQueries() {
  const query = "AI 模型最近有什麼進展？";
  const qVec = (await openai.embeddings.create({
    model: EMBEDDING_MODEL,
    input: query,
  })).data[0].embedding;

  const result = await qdrant.query(collection, {
    query: qVec,
    limit: 3,
    with_payload: true,
  });

  console.log(`查詢：${query}`);
  for (const [i, p] of result.points.entries()) {
    console.log(`第 ${i + 1} 名 | score=${p.score.toFixed(4)}`);
    console.log(`  類別：${p.payload.category}｜年份：${p.payload.year}`);
    console.log(`  內容：${p.payload.text}`);
  }

  const filtered = await qdrant.query(collection, {
    query: qVec,
    limit: 3,
    with_payload: true,
    filter: {
      must: [
        {
          key: "category",
          match: { value: "科技" },
        },
      ],
    },
  });

  console.log("\n只看科技類：");
  for (const [i, p] of filtered.points.entries()) {
    console.log(`第 ${i + 1} 名 | score=${p.score.toFixed(4)} | ${p.payload.text}`);
  }
}

await ensureCollection();
await upsertData();
await runQueries();
