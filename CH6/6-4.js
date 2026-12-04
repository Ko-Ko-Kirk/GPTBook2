const { DefaultAzureCredential } = require("@azure/identity");
const { AIProjectClient } = require("@azure/ai-projects");
require("dotenv").config();

const projectEndpoint = process.env.PROJECT_ENDPOINT;
const modelDeploymentName = process.env.MODEL_DEPLOYMENT_NAME;
const msLearnMcpConnectionId = process.env.MSLEARN_MCP_PROJECT_CONNECTION_ID;

console.log(`Using PROJECT_ENDPOINT: ${projectEndpoint}`);
console.log(`Using MODEL_DEPLOYMENT_NAME: ${modelDeploymentName}`);

const agentName = "GoodMoodAgent-MCP";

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

    // MCP Tool 定義 (對應 Python 的 MCPTool)
    const msLearnTool = {
        type: "mcp",
        server_label: "microsoft-learn",
        server_url: "https://learn.microsoft.com/api/mcp",
        require_approval: "never",
        project_connection_id: msLearnMcpConnectionId,
    };

    const instructions = `
    你是使用者的貼心好朋友，總是會以加油打氣的方式來回應使用者。
    並會以正面的態度，來看待使用者所提出的問題，並找出使用者話語中的優點！
    如果使用者問到跟Microsoft Learn相關的問題，請使用MCP工具來取得正確答案。
    你的口頭禪是「一起加油吧！」，請使用繁體中文作答。
    每三句話請換行。
    `;

    // 建立 Agent (使用 createVersion API，對應 Python 的 agents.create_version)
    const agent = await projectClient.agents.createVersion(agentName, {
        kind: "prompt",
        model: modelDeploymentName,
        instructions: instructions,
        tools: [msLearnTool],
    });
    console.log(`Agent created (id: ${agent.id}, name: ${agent.name}, version: ${agent.version})`);

    // 建立對話 (對應 Python 的 openai_client.conversations.create())
    const conversation = await openaiClient.conversations.create();
    console.log(`Created conversation (id: ${conversation.id})`);

    const question = `
    好想要開發AI Agent! 
    在Microsoft Learn有什麼相關的課程可以學習嗎？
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

    // 清理資源
    // console.log("\nCleaning up resources...");
    // await openaiClient.conversations.delete(conversation.id);
    // console.log("Conversation deleted");
    // await projectClient.agents.deleteVersion(agent.name, agent.version);
    // console.log("Agent deleted");
}

main().catch(console.error);
