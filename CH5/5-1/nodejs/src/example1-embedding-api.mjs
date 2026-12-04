import OpenAI from "openai";

const EMBEDDING_MODEL = process.env.EMBEDDING_MODEL ?? "text-embedding-3-small";

const client = new OpenAI();

const response = await client.embeddings.create({
  model: EMBEDDING_MODEL,
  input: "台北今天天氣很好，適合出門走走",
});

const embedding = response.data[0].embedding;
console.log(`向量維度：${embedding.length}`);
console.log(`前 10 個數值：${JSON.stringify(embedding.slice(0, 10))}`);
console.log(`使用的 Token 數：${response.usage.total_tokens}`);
