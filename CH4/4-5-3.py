from openai import OpenAI

endpoint = "https://xxxxxxxx.azure.com/openai/v1/"
deployment_name = "gpt-5.2-chat"
api_key = "xxxxxxxxxxxxx"

llm_client = OpenAI(base_url=endpoint, api_key=api_key)

system_message = """
你是一個很會說故事的人，
請用繁體中文來回答，不超過200字。
"""
question = """
萊恩、伊安與柯克是同一間公司的生成式AI應用開發工程師。
請撰寫一小段他們之間在辦公室裡的日常對話。
有人是開心的、有人是不開心的、有人是普通的。
"""

response = llm_client.responses.create(
    model=deployment_name,
    instructions=system_message,
    input=question,
)

print(f"問: {question}")
print(f"答: {response.output_text}")

result = response.output_text

key = "xxxxxxxxxxx"
language_endpoint = "https://xxxxxx.services.ai.azure.com/"

from azure.ai.textanalytics import TextAnalyticsClient
from azure.core.credentials import AzureKeyCredential


# Authenticate the client using your key and endpoint
def authenticate_client():
    ta_credential = AzureKeyCredential(key)
    text_analytics_client = TextAnalyticsClient(
        endpoint=language_endpoint,
        credential=ta_credential,
    )
    return text_analytics_client


text_client = authenticate_client()


# Example method for detecting sensitive information (PII) from text
def azure_sentiment(this_story):
    documents = [
        this_story,
    ]
    result = text_client.analyze_sentiment(
        documents, show_opinion_mining=True, language="zh"
    )
    docs = [doc for doc in result if not doc.is_error]

    sentence_sentiments = ""
    # print("Let's visualize the sentiment of each of these documents")
    for idx, doc in enumerate(docs):
        # print(f"Document text: {documents[idx]}")
        print(f"整體情緒 : {doc.sentiment}")
        for sentence in doc.sentences:
            print(f"句子 : {sentence.text}")
            print(f"句子情緒 : {sentence.sentiment}")
            sentence_sentiments += (
                f"句子 : {sentence.text} 情緒 : {sentence.sentiment}\n"
            )
    return sentence_sentiments


sentence_sentiments = azure_sentiment(result)


def azure_recognize_entity(this_story):
    documents = [
        this_story,
    ]
    result = text_client.recognize_entities(documents, language="zh")
    docs = [doc for doc in result if not doc.is_error]

    analysis_entities = ""
    for idx, doc in enumerate(docs):
        print(f"{documents[idx]}")
        # print("Named Entities:")
        for entity in doc.entities:
            print(
                f"\t詞: {entity.text}, 分類: {entity.category}, 子分類: {entity.subcategory}, 信心分數: {entity.confidence_score}"
            )
            analysis_entities += f"詞: {entity.text}, 分類: {entity.category}, 子分類: {entity.subcategory}, 信心分數: {entity.confidence_score}\n"
    return analysis_entities


analysis_entities = azure_recognize_entity(result)


system_message = """
你是一個很會分析事情的人，
請用繁體中文來回答，不超過200字。
"""
question = f"""
請根據Azure AI分析的結果，來說明：
列出故事中的人物名字，以及他們的心情狀態。
故事人事時地物分析結果:
{analysis_entities}
故事句子情緒分析結果:
{sentence_sentiments}
"""

response = llm_client.responses.create(
    model=deployment_name,
    instructions=system_message,
    input=question,
)

print(f"問: {question}")
print(f"答: {response.output_text}")
