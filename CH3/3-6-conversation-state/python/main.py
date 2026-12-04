import os

from dotenv import load_dotenv
from openai import OpenAI


load_dotenv()
client = OpenAI()
model = os.getenv("OPENAI_MODEL", "gpt-5.6-luna")
conversation = client.conversations.create()

print(f"model={model}")
print(f"conversation_id={conversation.id}")
print()

try:
    first = client.responses.create(
        model=model,
        conversation=conversation.id,
        instructions="請使用臺灣繁體中文，不要使用簡體中文。",
        input="請記住：我們要做一個 AI 文章摘要 API，給部落格後台使用。請簡短確認。",
        reasoning={"effort": "low"},
        max_output_tokens=800,
    )
    if first.status == "incomplete":
        reason = first.incomplete_details.reason if first.incomplete_details else "unknown"
        raise RuntimeError(f"第一輪未完成：{reason}")

    print("ROUND 1")
    print(first.output_text)

    second = client.responses.create(
        model=model,
        conversation=conversation.id,
        instructions="請使用臺灣繁體中文，不要使用簡體中文。",
        input="請接著列出這個 API 應該提供的三個 endpoint，並延續上一輪的產品情境。",
        reasoning={"effort": "low"},
        max_output_tokens=1000,
    )
    if second.status == "incomplete":
        reason = second.incomplete_details.reason if second.incomplete_details else "unknown"
        raise RuntimeError(f"第二輪未完成：{reason}")

    print()
    print("ROUND 2")
    print(second.output_text)
finally:
    client.conversations.delete(conversation.id)

print()
print("conversation_deleted=true")
