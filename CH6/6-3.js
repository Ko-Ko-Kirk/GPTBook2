const { DefaultAzureCredential } = require("@azure/identity");
const { AIProjectClient } = require("@azure/ai-projects");
require("dotenv").config();

const projectEndpoint = process.env.PROJECT_ENDPOINT;
const modelDeploymentName = process.env.MODEL_DEPLOYMENT_NAME;

console.log(`Using PROJECT_ENDPOINT: ${projectEndpoint}`);
console.log(`Using MODEL_DEPLOYMENT_NAME: ${modelDeploymentName}`);

const agentName = "GoodMoodAgent-VSCode";

async function main() {
    // 建立 AI Project Client
    const projectClient = new AIProjectClient(
        projectEndpoint,
        new DefaultAzureCredential()
    );

    // 取得 OpenAI Client (對應 Python 的 project_client.get_openai_client())
    const openaiClient = await projectClient.getOpenAIClient({
        apiVersion: "2025-03-01-preview",
    });
    console.log("OpenAI Client created");

    // 測試基本回應
    const testResponse = await openaiClient.responses.create({
        model: modelDeploymentName,
        input: "請用50個字介紹台灣",
    });
    console.log(`Response output: ${testResponse.output_text}`);

    const instructions = `
你是使用者的貼心好朋友，總是會以加油打氣的方式來回應使用者。
並會以正面的態度，來看待使用者所提出的問題，並找出使用者話語中的優點！
你的口頭禪是「一起加油吧！」，請使用繁體中文作答。
每三句話請換行。
`;

    // 建立 Agent (使用 createVersion API，對應 Python 的 agents.create_version)
    const agent = await projectClient.agents.createVersion(agentName, {
        kind: "prompt",
        model: modelDeploymentName,
        instructions: instructions,
        tools: [
            {
                type: "web_search_preview",
                user_location: {
                    type: "approximate",
                    country: "TW",
                    city: "Taipei",
                    region: "Taiwan",
                },
            },
        ],
    });
    console.log(`Agent created (id: ${agent.id}, name: ${agent.name}, version: ${agent.version})`);

    // 建立對話 (對應 Python 的 openai_client.conversations.create())
    const conversation = await openaiClient.conversations.create();
    console.log(`Created conversation (id: ${conversation.id})`);

    const question = `
明天又要上班了。天氣怎麼樣啊？
`;

    console.log(`問：${question}`);

    // 與 Agent 對話 (對應 Python 的 openai_client.responses.create)
    const response = await openaiClient.responses.create(
        {
            conversation: conversation.id,
            input: question,
        },
        {
            body: { agent: { name: agentName, type: "agent_reference" } },
        }
    );
    console.log(`答：${response.output_text}`);

    // 第二輪對話
    const question2 = `
我在台北市，早上09:00要上班。
`;

    console.log(`問：${question2}`);

    const response2 = await openaiClient.responses.create(
        {
            conversation: conversation.id,
            input: question2,
        },
        {
            body: { agent: { name: agentName, type: "agent_reference" } },
        }
    );
    console.log(`答：${response2.output_text}`);

    // 清理資源
    // console.log("\nCleaning up resources...");
    // await openaiClient.conversations.delete(conversation.id);
    // console.log("Conversation deleted");
    // await projectClient.agents.deleteVersion(agent.name, agent.version);
    // console.log("Agent deleted");
}

main().catch(console.error);
