import json
import os

from dotenv import load_dotenv
from openai import OpenAI


load_dotenv()

INVENTORY = {
    "咖啡豆": {"stock": 12, "location": "A1"},
    "濾杯": {"stock": 5, "location": "B2"},
    "手沖壺": {"stock": 0, "location": "C1"},
}


def get_inventory(product_name: str) -> dict:
    item = INVENTORY.get(product_name)
    if item is None:
        return {"found": False, "product_name": product_name}
    return {"found": True, "product_name": product_name, **item}


tools = [
    {
        "type": "function",
        "name": "get_inventory",
        "description": "查詢本地商品庫存與存放位置。",
        "strict": True,
        "parameters": {
            "type": "object",
            "properties": {
                "product_name": {"type": "string", "minLength": 1, "maxLength": 40}
            },
            "required": ["product_name"],
            "additionalProperties": False,
        },
    }
]

client = OpenAI()
model = os.getenv("OPENAI_MODEL", "gpt-5.6-luna")
max_tool_rounds = 4


def require_completed(response) -> None:
    if response.status != "completed":
        details = getattr(response, "incomplete_details", None)
        reason = getattr(details, "reason", None) or "unknown"
        raise RuntimeError(f"回應未完成：{response.status} ({reason})")


def execute_tool(name: str, raw_arguments: str) -> tuple[dict, dict]:
    try:
        arguments = json.loads(raw_arguments)
    except json.JSONDecodeError:
        return {"raw": raw_arguments}, {"error": "invalid_json"}

    if name != "get_inventory":
        return arguments, {"error": "unsupported_tool", "tool": name}
    if not isinstance(arguments, dict) or set(arguments) != {"product_name"}:
        return arguments, {"error": "invalid_arguments"}

    product_name = arguments.get("product_name")
    if not isinstance(product_name, str):
        return arguments, {"error": "product_name_must_be_string"}
    product_name = product_name.strip()
    if not 1 <= len(product_name) <= 40:
        return arguments, {"error": "product_name_length_out_of_range"}

    arguments["product_name"] = product_name
    return arguments, get_inventory(product_name)

print(f"model={model}")
print("tool_choice=required")
print()

response = client.responses.create(
    model=model,
    instructions="請使用臺灣繁體中文，不要使用簡體中文。",
    input="請問手沖壺還有庫存嗎？請回答給門市人員。",
    tools=tools,
    tool_choice="required",
    parallel_tool_calls=False,
    reasoning={"effort": "low"},
    max_output_tokens=800,
)

tool_round = 0
while True:
    require_completed(response)
    function_calls = [item for item in response.output if item.type == "function_call"]
    if not function_calls:
        if not response.output_text:
            raise RuntimeError("模型沒有產生工具呼叫或最終回答。")
        break
    if tool_round >= max_tool_rounds:
        raise RuntimeError(f"工具呼叫超過 {max_tool_rounds} 輪，已停止。")

    tool_round += 1
    tool_outputs = []
    for function_call in function_calls:
        arguments, tool_result = execute_tool(
            function_call.name,
            function_call.arguments,
        )
        tool_result_json = json.dumps(tool_result, ensure_ascii=False)

        print(f"tool_round={tool_round}")
        print(f"tool_call={function_call.name}")
        print(f"arguments={json.dumps(arguments, ensure_ascii=False)}")
        print(f"tool_result={tool_result_json}")

        tool_outputs.append(
            {
                "type": "function_call_output",
                "call_id": function_call.call_id,
                "output": tool_result_json,
            }
        )

    response = client.responses.create(
        model=model,
        instructions="請使用臺灣繁體中文，不要使用簡體中文。",
        previous_response_id=response.id,
        input=tool_outputs,
        tools=tools,
        tool_choice="auto",
        parallel_tool_calls=False,
        reasoning={"effort": "low"},
        max_output_tokens=800,
    )

print()
print("final_answer:")
print(response.output_text)
