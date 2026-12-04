from openai import OpenAI
from qdrant_client import QdrantClient, models

import os

EMBEDDING_MODEL = os.environ.get("EMBEDDING_MODEL", "text-embedding-3-small")
VECTOR_SIZE = int(os.environ.get("VECTOR_SIZE", "1536"))

COLLECTION = "my_articles"

client = QdrantClient(url="http://localhost:6333")
openai_client = OpenAI()


def ensure_collection() -> None:
    if client.collection_exists(COLLECTION):
        client.delete_collection(COLLECTION)

    client.create_collection(
        collection_name=COLLECTION,
        vectors_config=models.VectorParams(size=VECTOR_SIZE, distance=models.Distance.COSINE),
    )


def upsert_data() -> None:
    articles = [
        {"id": 1, "text": "GPT-5 在推理與程式能力上有顯著提升。", "category": "科技", "year": 2025},
        {"id": 2, "text": "永康街有許多知名台灣小吃。", "category": "美食", "year": 2024},
        {"id": 3, "text": "向量資料庫能快速執行近似最近鄰搜尋。", "category": "科技", "year": 2025},
    ]

    emb = openai_client.embeddings.create(
        model=EMBEDDING_MODEL,
        input=[a["text"] for a in articles],
    )

    points = []
    for article, item in zip(articles, emb.data):
        points.append(
            models.PointStruct(
                id=article["id"],
                vector=item.embedding,
                payload={
                    "text": article["text"],
                    "category": article["category"],
                    "year": article["year"],
                },
            )
        )

    client.upsert(collection_name=COLLECTION, points=points)


def query_examples() -> None:
    query = "AI 模型最近有什麼進展？"
    query_vec = openai_client.embeddings.create(
        model=EMBEDDING_MODEL,
        input=query,
    ).data[0].embedding

    result = client.query_points(
        collection_name=COLLECTION,
        query=query_vec,
        limit=3,
        with_payload=True,
    )

    print(f"查詢：{query}")
    for i, p in enumerate(result.points, start=1):
        print(f"第 {i} 名 | score={p.score:.4f}")
        print(f"  類別：{p.payload.get('category')}｜年份：{p.payload.get('year')}")
        print(f"  內容：{p.payload.get('text')}")

    filtered = client.query_points(
        collection_name=COLLECTION,
        query=query_vec,
        limit=3,
        with_payload=True,
        query_filter=models.Filter(
            must=[models.FieldCondition(key="category", match=models.MatchValue(value="科技"))]
        ),
    )

    print("\n只看科技類：")
    for i, p in enumerate(filtered.points, start=1):
        print(f"第 {i} 名 | score={p.score:.4f} | {p.payload.get('text')}")


def main() -> None:
    ensure_collection()
    upsert_data()
    query_examples()


if __name__ == "__main__":
    main()
