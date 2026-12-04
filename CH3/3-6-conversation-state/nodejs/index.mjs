import OpenAI from "openai";

const client = new OpenAI();
const model = process.env.OPENAI_MODEL ?? "gpt-5.6-luna";
const conversation = await client.conversations.create();

console.log(`model=${model}`);
console.log(`conversation_id=${conversation.id}`);
console.log();

try {
  const first = await client.responses.create({
    model,
    conversation: conversation.id,
    instructions: "請使用臺灣繁體中文，不要使用簡體中文。",
    input: "請記住：我們要做一個 AI 文章摘要 API，給部落格後台使用。請簡短確認。",
    reasoning: { effort: "low" },
    max_output_tokens: 800,
  });
  if (first.status === "incomplete") {
    throw new Error(`第一輪未完成：${first.incomplete_details?.reason ?? "unknown"}`);
  }

  console.log("ROUND 1");
  console.log(first.output_text);

  const second = await client.responses.create({
    model,
    conversation: conversation.id,
    instructions: "請使用臺灣繁體中文，不要使用簡體中文。",
    input: "請接著列出這個 API 應該提供的三個 endpoint，並延續上一輪的產品情境。",
    reasoning: { effort: "low" },
    max_output_tokens: 1000,
  });
  if (second.status === "incomplete") {
    throw new Error(`第二輪未完成：${second.incomplete_details?.reason ?? "unknown"}`);
  }

  console.log();
  console.log("ROUND 2");
  console.log(second.output_text);
} finally {
  await client.conversations.delete(conversation.id);
}

console.log();
console.log("conversation_deleted=true");
