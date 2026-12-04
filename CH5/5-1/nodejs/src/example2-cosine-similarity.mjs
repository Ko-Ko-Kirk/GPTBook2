import OpenAI from "openai";

const EMBEDDING_MODEL = process.env.EMBEDDING_MODEL ?? "text-embedding-3-small";

const client = new OpenAI();

async function getEmbedding(text) {
  const response = await client.embeddings.create({
    model: EMBEDDING_MODEL,
    input: text,
  });
  return response.data[0].embedding;
}

function cosineSimilarity(a, b) {
  let dot = 0;
  let normA = 0;
  let normB = 0;
  for (let i = 0; i < a.length; i++) {
    dot += a[i] * b[i];
    normA += a[i] * a[i];
    normB += b[i] * b[i];
  }
  return dot / (Math.sqrt(normA) * Math.sqrt(normB));
}

const pairs = [
  ["台北天氣如何", "台北今天會下雨嗎", "同義句"],
  ["我想學 Python", "Python 入門教學推薦", "高度相關"],
  ["今天午餐吃什麼", "明天股市會漲嗎", "完全無關"],
  ["蘋果很好吃", "蘋果股價大漲", "字同義不同"],
];

for (const [a, b, label] of pairs) {
  const embA = await getEmbedding(a);
  const embB = await getEmbedding(b);
  const score = cosineSimilarity(embA, embB);
  console.log(`[${label}] ${a} vs ${b}`);
  console.log(`  Cosine Similarity: ${score.toFixed(4)}\n`);
}
