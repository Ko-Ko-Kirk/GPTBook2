import os
from pypdf import PdfReader
from openai import OpenAI
from qdrant_client import QdrantClient, models

PDF_PATH = os.environ.get("RAG_PDF_PATH", "your-document.pdf")
QDRANT_URL = os.environ.get("QDRANT_URL", "http://localhost:6333")
COLLECTION = os.environ.get("QDRANT_COLLECTION", "pdf_documents")
EMBEDDING_MODEL = os.environ.get("EMBEDDING_MODEL", "text-embedding-3-small")
CHAT_MODEL = os.environ.get("CHAT_MODEL", "gpt-5.5")
VECTOR_SIZE = int(os.environ.get("VECTOR_SIZE", "1536"))
CHUNK_SIZE = 500
CHUNK_OVERLAP = 100
TOP_K = 3

openai_client = OpenAI()
qdrant = QdrantClient(url=QDRANT_URL)


def load_pdf(file_path: str) -> list[dict]:
    reader = PdfReader(file_path)
    pages = []
    for i, page in enumerate(reader.pages, start=1):
        text = page.extract_text() or ""
        text = "\n".join(line.strip() for line in text.splitlines() if line.strip())
        if text:
            pages.append({"page": i, "text": text})
    return pages


def chunk_pages(pages: list[dict], source: str) -> list[dict]:
    chunks = []
    idx = 0
    for p in pages:
        text = p["text"]
        start = 0
        while start < len(text):
            part = text[start : start + CHUNK_SIZE]
            if part.strip():
                chunks.append(
                    {
                        "chunk_index": idx,
                        "source": source,
                        "page": p["page"],
                        "text": part,
                    }
                )
                idx += 1
            start += CHUNK_SIZE - CHUNK_OVERLAP
    return chunks


def recreate_collection() -> None:
    if qdrant.collection_exists(COLLECTION):
        qdrant.delete_collection(COLLECTION)
    qdrant.create_collection(
        collection_name=COLLECTION,
        vectors_config=models.VectorParams(size=VECTOR_SIZE, distance=models.Distance.COSINE),
    )


def embed_texts(texts: list[str], batch_size: int = 50) -> list[list[float]]:
    vectors = []
    for i in range(0, len(texts), batch_size):
        batch = texts[i : i + batch_size]
        resp = openai_client.embeddings.create(model=EMBEDDING_MODEL, input=batch)
        vectors.extend([d.embedding for d in resp.data])
        print(f"Embedding 進度：{min(i + batch_size, len(texts))}/{len(texts)}")
    return vectors


def build_index(chunks: list[dict]) -> None:
    vectors = embed_texts([c["text"] for c in chunks])
    points = []
    for i, (chunk, vector) in enumerate(zip(chunks, vectors), start=1):
        points.append(
            models.PointStruct(
                id=i,
                vector=vector,
                payload={
                    "source": chunk["source"],
                    "page": chunk["page"],
                    "chunk_index": chunk["chunk_index"],
                    "text": chunk["text"],
                },
            )
        )
    qdrant.upsert(collection_name=COLLECTION, points=points)
    print(f"已建立索引，共 {len(points)} 筆 chunk")


def retrieve(query: str, top_k: int = TOP_K) -> list[dict]:
    q_vec = openai_client.embeddings.create(model=EMBEDDING_MODEL, input=query).data[0].embedding
    result = qdrant.query_points(
        collection_name=COLLECTION,
        query=q_vec,
        limit=top_k,
        with_payload=True,
    )
    out = []
    for p in result.points:
        payload = p.payload or {}
        out.append(
            {
                "score": p.score,
                "source": payload.get("source", "unknown"),
                "page": payload.get("page", "?"),
                "text": payload.get("text", ""),
            }
        )
    return out


def ask(query: str, top_k: int = TOP_K) -> str:
    refs = retrieve(query, top_k=top_k)
    context = "\n\n".join(
        [f"[參考資料 {i+1}] 來源：{r['source']}, 第 {r['page']} 頁\n{r['text']}" for i, r in enumerate(refs)]
    )

    system_prompt = """你是一個專業的文件問答助理。請遵守：
1. 嚴格根據參考資料回答，不要使用外部知識。
2. 每個關鍵事實都要標註來源，格式：[檔名, 第 X 頁]。
3. 若資料不足，回答：根據提供的資料，我無法回答這個問題。
4. 請用繁體中文回答。
5. 結尾列出「參考來源」。"""

    user_prompt = f"""以下是檢索到的參考資料：

{context}

請回答問題：
{query}"""

    resp = openai_client.responses.create(
        model=CHAT_MODEL,
        instructions=system_prompt,
        input=user_prompt,
    )
    return resp.output_text


def main() -> None:
    if not os.path.exists(PDF_PATH):
        print(f"找不到檔案：{PDF_PATH}")
        print("請設定 RAG_PDF_PATH 環境變數，或直接修改 PDF_PATH。")
        return

    source = os.path.basename(PDF_PATH)
    pages = load_pdf(PDF_PATH)
    chunks = chunk_pages(pages, source)

    print(f"頁數：{len(pages)}")
    print(f"切塊數：{len(chunks)}")

    recreate_collection()
    build_index(chunks)

    print("\nRAG 系統就緒，輸入 quit 可離開。\n")

    while True:
        q = input("請輸入問題：").strip()
        if not q:
            continue
        if q.lower() == "quit":
            break

        print("\n思考中...\n")
        answer = ask(q)
        print(answer)
        print("-" * 60)


if __name__ == "__main__":
    main()
