import os

from dotenv import load_dotenv
from openai import OpenAI


load_dotenv()
client = OpenAI()
model = os.getenv("OPENAI_MODEL", "gpt-5.6-luna")

prompt = """
請分析以下 bug report。
請輸出四段：問題摘要、可能原因、修正步驟、風險提醒。
若資訊不足，請明確列出需要補充的資料。
回答請適合工程師閱讀，不要寫客服話術。
每段最多兩句。

Bug report：使用者在月底匯出報表時，UTC+8 訂單會少一天。
""".strip()

print(f"model={model}")
print("reasoning.effort=medium")
print("text.verbosity=medium")
print()

response = client.responses.create(
    model=model,
    instructions=(
        "你是協助工程團隊釐清問題的技術分析助理。"
        "請使用臺灣繁體中文，不要使用簡體中文。"
    ),
    input=prompt,
    reasoning={"effort": "medium"},
    text={"verbosity": "medium"},
    max_output_tokens=1200,
)

if response.status == "incomplete":
    reason = response.incomplete_details.reason if response.incomplete_details else "unknown"
    raise RuntimeError(f"回應未完成：{reason}")
if not response.output_text:
    raise RuntimeError("API 沒有回傳可顯示的文字。")

print(response.output_text)
