from azure.ai.textanalytics import TextAnalyticsClient
from azure.core.credentials import AzureKeyCredential

key = "xxxxxxx"
endpoint = "https://xxxxxxx.cognitiveservices.azure.com/"

# Authenticate the client using your key and endpoint
def authenticate_client():
    ta_credential = AzureKeyCredential(key)
    text_analytics_client = TextAnalyticsClient(
        endpoint=endpoint,
        credential=ta_credential,
    )
    return text_analytics_client


client = authenticate_client()


def azure_recognize_entity():
    documents = [
        """
        萊恩：「在桃園的購物中心逛街」。
        伊安：「在高雄的辦公室裡寫程式」。
        柯克：「在台中的市區開車兜風」。
        """,
    ]
    result = client.recognize_entities(documents, language="zh")
    docs = [doc for doc in result if not doc.is_error]

    for idx, doc in enumerate(docs):
        print(f"{documents[idx]}")
        # print("Named Entities:")
        for entity in doc.entities:
            print(
                f"\t詞: {entity.text}, 分類: {entity.category}, 子分類: {entity.subcategory}, 信心分數: {entity.confidence_score}"
            )


azure_recognize_entity()
