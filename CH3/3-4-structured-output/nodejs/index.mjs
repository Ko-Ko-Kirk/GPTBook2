import OpenAI from "openai";
import { zodTextFormat } from "openai/helpers/zod";
import { z } from "zod";

const client = new OpenAI();
const model = process.env.OPENAI_MODEL ?? "gpt-5.6-luna";

const BugSummary = z.object({
  title: z.string(),
  severity: z.enum(["low", "medium", "high", "critical"]),
  root_cause: z.string(),
  fix_steps: z.array(z.string()),
  risk_level: z.enum(["low", "medium", "high"]),
});

console.log(`model=${model}`);
console.log("output_schema=BugSummary");
console.log();

const response = await client.responses.parse({
  model,
  instructions: "請使用臺灣繁體中文，不要使用簡體中文。",
  input: "分析 bug：月底匯出報表時，UTC+8 訂單會少一天。",
  text: { format: zodTextFormat(BugSummary, "bug_summary") },
  reasoning: { effort: "medium" },
  max_output_tokens: 1600,
});

if (response.status === "incomplete") {
  throw new Error(`回應未完成：${response.incomplete_details?.reason ?? "unknown"}`);
}

const refusal = response.output
  .flatMap((item) => item.type === "message" ? item.content : [])
  .find((part) => part.type === "refusal");
if (refusal) {
  throw new Error(`模型拒絕回答：${refusal.refusal}`);
}
if (!response.output_parsed) {
  throw new Error("回應完成，但沒有取得可解析的結構化資料。");
}

console.log(JSON.stringify(response.output_parsed, null, 2));
