import OpenAI from "openai";

const inventory = {
  "咖啡豆": { stock: 12, location: "A1" },
  "濾杯": { stock: 5, location: "B2" },
  "手沖壺": { stock: 0, location: "C1" },
};

function getInventory(productName) {
  const item = inventory[productName];
  if (!item) return { found: false, product_name: productName };
  return { found: true, product_name: productName, ...item };
}

const tools = [
  {
    type: "function",
    name: "get_inventory",
    description: "查詢本地商品庫存與存放位置。",
    strict: true,
    parameters: {
      type: "object",
      properties: {
        product_name: { type: "string", minLength: 1, maxLength: 40 },
      },
      required: ["product_name"],
      additionalProperties: false,
    },
  },
];

const client = new OpenAI();
const model = process.env.OPENAI_MODEL ?? "gpt-5.6-luna";
const maxToolRounds = 4;

function requireCompleted(response) {
  if (response.status !== "completed") {
    const reason = response.incomplete_details?.reason ?? "unknown";
    throw new Error(`回應未完成：${response.status} (${reason})`);
  }
}

function executeTool(name, rawArguments) {
  let args;
  try {
    args = JSON.parse(rawArguments);
  } catch {
    return [{ raw: rawArguments }, { error: "invalid_json" }];
  }

  if (name !== "get_inventory") {
    return [args, { error: "unsupported_tool", tool: name }];
  }
  if (
    !args ||
    typeof args !== "object" ||
    Array.isArray(args) ||
    Object.keys(args).length !== 1 ||
    !("product_name" in args)
  ) {
    return [args, { error: "invalid_arguments" }];
  }
  if (typeof args.product_name !== "string") {
    return [args, { error: "product_name_must_be_string" }];
  }

  const productName = args.product_name.trim();
  if (productName.length < 1 || productName.length > 40) {
    return [args, { error: "product_name_length_out_of_range" }];
  }

  args.product_name = productName;
  return [args, getInventory(productName)];
}

console.log(`model=${model}`);
console.log("tool_choice=required");
console.log();

let response = await client.responses.create({
  model,
  instructions: "請使用臺灣繁體中文，不要使用簡體中文。",
  input: "請問手沖壺還有庫存嗎？請回答給門市人員。",
  tools,
  tool_choice: "required",
  parallel_tool_calls: false,
  reasoning: { effort: "low" },
  max_output_tokens: 800,
});

let toolRound = 0;
while (true) {
  requireCompleted(response);
  const functionCalls = response.output.filter((item) => item.type === "function_call");
  if (functionCalls.length === 0) {
    if (!response.output_text) {
      throw new Error("模型沒有產生工具呼叫或最終回答。");
    }
    break;
  }
  if (toolRound >= maxToolRounds) {
    throw new Error(`工具呼叫超過 ${maxToolRounds} 輪，已停止。`);
  }

  toolRound += 1;
  const toolOutputs = functionCalls.map((functionCall) => {
    const [args, toolResult] = executeTool(
      functionCall.name,
      functionCall.arguments,
    );

    console.log(`tool_round=${toolRound}`);
    console.log(`tool_call=${functionCall.name}`);
    console.log(`arguments=${JSON.stringify(args)}`);
    console.log(`tool_result=${JSON.stringify(toolResult)}`);

    return {
      type: "function_call_output",
      call_id: functionCall.call_id,
      output: JSON.stringify(toolResult),
    };
  });

  response = await client.responses.create({
    model,
    instructions: "請使用臺灣繁體中文，不要使用簡體中文。",
    previous_response_id: response.id,
    input: toolOutputs,
    tools,
    tool_choice: "auto",
    parallel_tool_calls: false,
    reasoning: { effort: "low" },
    max_output_tokens: 800,
  });
}

console.log();
console.log("final_answer:");
console.log(response.output_text);
