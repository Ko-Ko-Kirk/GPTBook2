const { TextAnalyticsClient, AzureKeyCredential } = require("@azure/ai-text-analytics");

// Azure Language 設定
const key = "xxxxxx";
const endpoint = "xxxxx";

// 建立 Text Analytics Client
function authenticateClient() {
    const textAnalyticsClient = new TextAnalyticsClient(
        endpoint,
        new AzureKeyCredential(key)
    );
    return textAnalyticsClient;
}

const client = authenticateClient();

// 情緒分析
async function azureSentiment() {
    const documents = [
        `萊恩：「今天不開心」。
        伊安：「今天真開心」。
        柯克：「今天普普通通」。`,
    ];

    const results = await client.analyzeSentiment(documents, "zh", {
        includeOpinionMining: true,
    });

    for (const result of results) {
        if (!result.error) {
            console.log(`整體情緒 : ${result.sentiment}`);
            for (const sentence of result.sentences) {
                console.log(`句子 : ${sentence.text}`);
                console.log(`句子情緒 : ${sentence.sentiment}`);
            }
        } else {
            console.log(`Error: ${result.error}`);
        }
    }
}

azureSentiment().catch(console.error);
