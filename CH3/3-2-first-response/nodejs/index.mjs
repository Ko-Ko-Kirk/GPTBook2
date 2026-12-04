import OpenAI from "openai";

const client = new OpenAI();
const model = process.env.OPENAI_MODEL ?? "gpt-5.6-luna";

console.log(`model=${model}`);
console.log("reasoning.effort=low");
console.log("text.verbosity=low");
console.log();

const response = await client.responses.create({
  model,
  instructions: "請使用臺灣繁體中文，不要使用簡體中文。",
  input: "請用三句話說明 Responses API 適合用在哪些工作。",
  reasoning: { effort: "low" },
  text: { verbosity: "low" },
  max_output_tokens: 800,
});

if (response.status === "incomplete") {
  throw new Error(`回應未完成：${response.incomplete_details?.reason ?? "unknown"}`);
}
if (!response.output_text) {
  throw new Error("API 沒有回傳可顯示的文字。");
}

console.log(response.output_text);
console.log();
console.log(`response_id=${response.id}`);
if (response.usage) {
  console.log(`tokens=${response.usage.total_tokens}`);
}
