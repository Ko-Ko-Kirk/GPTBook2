const OpenAI = require("openai");
const { TextAnalyticsClient, AzureKeyCredential } = require("@azure/ai-text-analytics");

// OpenAI 設定
const openaiEndpoint = "xxxxxxxx";
const deploymentName = "xxxxxxxx";
const openaiApiKey = "xxxxxxxx";

const llmClient = new OpenAI({
    baseURL: openaiEndpoint,
    apiKey: openaiApiKey,
});

// Azure Language 設定
const languageKey = "xxxxxxxx";
const languageEndpoint = "xxxxxxxx";
// 建立 Text Analytics Client
function authenticateClient() {
    return new TextAnalyticsClient(
        languageEndpoint,
        new AzureKeyCredential(languageKey)
    );
}

const textClient = authenticateClient();

// 情緒分析
async function azureSentiment(thisStory) {
    const documents = [thisStory];
    const results = await textClient.analyzeSentiment(documents, "zh", {
        includeOpinionMining: true,
    });

    let sentenceSentiments = "";
    for (const result of results) {
        if (!result.error) {
            console.log(`整體情緒 : ${result.sentiment}`);
            for (const sentence of result.sentences) {
                console.log(`句子 : ${sentence.text}`);
                console.log(`句子情緒 : ${sentence.sentiment}`);
                sentenceSentiments += `句子 : ${sentence.text} 情緒 : ${sentence.sentiment}\n`;
            }
        }
    }
    return sentenceSentiments;
}

// 實體辨識
async function azureRecognizeEntity(thisStory) {
    const documents = [thisStory];
    const results = await textClient.recognizeEntities(documents, "zh");

    let analysisEntities = "";
    for (let idx = 0; idx < results.length; idx++) {
        const result = results[idx];
        if (!result.error) {
            console.log(documents[idx]);
            for (const entity of result.entities) {
                console.log(
                    `\t詞: ${entity.text}, 分類: ${entity.category}, 子分類: ${entity.subCategory || "N/A"}, 信心分數: ${entity.confidenceScore}`
                );
                analysisEntities += `詞: ${entity.text}, 分類: ${entity.category}, 子分類: ${entity.subCategory || "N/A"}, 信心分數: ${entity.confidenceScore}\n`;
            }
        }
    }
    return analysisEntities;
}

async function main() {
    // 第一步：生成故事
    const systemMessage1 = `
    你是一個很會說故事的人，
    請用繁體中文來回答，不超過200字。
    `;
    const question1 = `
    萊恩、伊安與柯克是同一間公司的生成式AI應用開發工程師。
    請撰寫一小段他們之間在辦公室裡的日常對話。
    有人是開心的、有人是不開心的、有人是普通的。
    `;

    const response1 = await llmClient.responses.create({
        model: deploymentName,
        instructions: systemMessage1,
        input: question1,
    });

    const storyResult = response1.output_text;
    console.log(`問: ${question1}`);
    console.log(`答: ${storyResult}`);

    // 第二步：情緒分析
    const sentenceSentiments = await azureSentiment(storyResult);

    // 第三步：實體辨識
    const analysisEntities = await azureRecognizeEntity(storyResult);

    // 第四步：根據分析結果做總結
    const systemMessage2 = `
    你是一個很會分析事情的人，
    請用繁體中文來回答，不超過200字。
    `;
    const question2 = `
    請根據Azure AI分析的結果，來說明：
    列出故事中的人物名字，以及他們的心情狀態。
    故事人事時地物分析結果:
    ${analysisEntities}
    故事句子情緒分析結果:
    ${sentenceSentiments}
    `;

    const response2 = await llmClient.responses.create({
        model: deploymentName,
        instructions: systemMessage2,
        input: question2,
    });

    console.log(`問: ${question2}`);
    console.log(`答: ${response2.output_text}`);
}

main().catch(console.error);
