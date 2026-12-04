
key = "xxxxxxx"
endpoint = "https://xxxxxxx.cognitiveservices.azure.com/"

from azure.ai.textanalytics import TextAnalyticsClient
from azure.core.credentials import AzureKeyCredential


# Authenticate the client using your key and endpoint
def authenticate_client():
    ta_credential = AzureKeyCredential(key)
    text_analytics_client = TextAnalyticsClient(
        endpoint=endpoint,
        credential=ta_credential,
    )
    return text_analytics_client


client = authenticate_client()


# Example method for detecting sensitive information (PII) from text
def azure_sentiment():
    documents = [
        """萊恩：「今天不開心」。
        伊安：「今天真開心」。
        柯克：「今天普普通通」。
        """,
    ]
    result = client.analyze_sentiment(
        documents, show_opinion_mining=True, language="zh"
    )
    docs = [doc for doc in result if not doc.is_error]

    # print("Let's visualize the sentiment of each of these documents")
    for idx, doc in enumerate(docs):
        # print(f"Document text: {documents[idx]}")
        print(f"整體情緒 : {doc.sentiment}")
        for sentence in doc.sentences:
            print(f"句子 : {sentence.text}")
            print(f"句子情緒 : {sentence.sentiment}")


azure_sentiment()
