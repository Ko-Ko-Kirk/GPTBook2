import os
from typing import Literal

from dotenv import load_dotenv
from openai import OpenAI
from pydantic import BaseModel


load_dotenv()


class BugSummary(BaseModel):
    title: str
    severity: Literal["low", "medium", "high", "critical"]
    root_cause: str
    fix_steps: list[str]
    risk_level: Literal["low", "medium", "high"]


def find_refusal(response) -> str | None:
    for item in response.output:
        for part in getattr(item, "content", []):
            refusal = getattr(part, "refusal", None)
            if refusal:
                return refusal
    return None


client = OpenAI()
model = os.getenv("OPENAI_MODEL", "gpt-5.6-luna")

print(f"model={model}")
print("output_schema=BugSummary")
print()

response = client.responses.parse(
    model=model,
    instructions="請使用臺灣繁體中文，不要使用簡體中文。",
    input="分析 bug：月底匯出報表時，UTC+8 訂單會少一天。",
    text_format=BugSummary,
    reasoning={"effort": "medium"},
    max_output_tokens=1600,
)

if response.status == "incomplete":
    reason = response.incomplete_details.reason if response.incomplete_details else "unknown"
    raise RuntimeError(f"回應未完成：{reason}")
if refusal := find_refusal(response):
    raise RuntimeError(f"模型拒絕回答：{refusal}")
if response.output_parsed is None:
    raise RuntimeError("回應完成，但沒有取得可解析的結構化資料。")

print(response.output_parsed.model_dump_json(indent=2, ensure_ascii=False))
