from openai import OpenAI

import os

EMBEDDING_MODEL = os.environ.get("EMBEDDING_MODEL", "text-embedding-3-small")


def main() -> None:
    client = OpenAI()
    response = client.embeddings.create(
        model=EMBEDDING_MODEL,
        input="台北今天天氣很好，適合出門走走",
    )

    embedding = response.data[0].embedding
    print(f"向量維度：{len(embedding)}")
    print(f"前 10 個數值：{embedding[:10]}")
    print(f"使用的 Token 數：{response.usage.total_tokens}")


if __name__ == "__main__":
    main()
