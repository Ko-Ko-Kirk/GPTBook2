import numpy as np
from openai import OpenAI

import os

EMBEDDING_MODEL = os.environ.get("EMBEDDING_MODEL", "text-embedding-3-small")


client = OpenAI()


def get_embedding(text: str) -> list[float]:
    response = client.embeddings.create(
        model=EMBEDDING_MODEL,
        input=text,
    )
    return response.data[0].embedding


def cosine_similarity(a: list[float], b: list[float]) -> float:
    va = np.array(a)
    vb = np.array(b)
    return float(np.dot(va, vb) / (np.linalg.norm(va) * np.linalg.norm(vb)))


def main() -> None:
    pairs = [
        ("台北天氣如何", "台北今天會下雨嗎", "同義句"),
        ("我想學 Python", "Python 入門教學推薦", "高度相關"),
        ("今天午餐吃什麼", "明天股市會漲嗎", "完全無關"),
        ("蘋果很好吃", "蘋果股價大漲", "字同義不同"),
    ]

    for text_a, text_b, label in pairs:
        emb_a = get_embedding(text_a)
        emb_b = get_embedding(text_b)
        score = cosine_similarity(emb_a, emb_b)
        print(f"[{label}] {text_a} vs {text_b}")
        print(f"  Cosine Similarity: {score:.4f}\n")


if __name__ == "__main__":
    main()
