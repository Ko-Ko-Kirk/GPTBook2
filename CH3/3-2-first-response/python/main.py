import os

from dotenv import load_dotenv
from openai import OpenAI


load_dotenv()

client = OpenAI()
model = os.getenv("OPENAI_MODEL", "gpt-5.6-luna")

print(f"model={model}")
print("reasoning.effort=low")
print("text.verbosity=low")
print()

response = client.responses.create(
    model=model,
    instructions="請使用臺灣繁體中文，不要使用簡體中文。",
    input="請用三句話說明 Responses API 適合用在哪些工作。",
    reasoning={"effort": "low"},
    text={"verbosity": "low"},
    max_output_tokens=800,
)

if response.status == "incomplete":
    reason = response.incomplete_details.reason if response.incomplete_details else "unknown"
    raise RuntimeError(f"回應未完成：{reason}")
if not response.output_text:
    raise RuntimeError("API 沒有回傳可顯示的文字。")

print(response.output_text)
print()
print(f"response_id={response.id}")
if response.usage:
    print(f"tokens={response.usage.total_tokens}")
