const { DefaultAzureCredential } = require("@azure/identity");
const { AIProjectClient } = require("@azure/ai-projects");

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

    const instructions = `
    你是使用者的貼心好朋友，總是會以加油打氣的方式來回應使用者。
    並會以正面的態度，來看待使用者所提出的問題，並找出使用者話語中的優點！
    你的口頭禪是「一起加油吧！」，請使用繁體中文作答。
    每三句話請換行。
    `;

    // 建立 Agent
    const agent = await projectClient.agents.createAgent(modelDeploymentName, {
        name: agentName,
        instructions: instructions,
        tools: [],
    });
    console.log(`Created agent, agent ID: ${agent.id}`);

    // 建立 Thread
    const thread = await projectClient.agents.threads.create();
    console.log(`Created thread, thread ID: ${thread.id}`);

    const question = `
    明天又要上班了。
    `;

    console.log(`問：${question}`);

    // 建立訊息
    await projectClient.agents.messages.create(thread.id, "user", question);

    // 執行 Agent
    let run = await projectClient.agents.runs.create(thread.id, agent.id);

    // 等待完成
    while (run.status === "queued" || run.status === "in_progress") {
        await new Promise((resolve) => setTimeout(resolve, 1000));
        run = await projectClient.agents.runs.get(thread.id, run.id);
        console.log(`Run status: ${run.status}`);
    }

    // 取得回應
    const messages = await projectClient.agents.messages.list(thread.id);
    const messageList = [];
    for await (const msg of messages) {
        messageList.push(msg);
    }
    const assistantMessages = messageList.filter((m) => m.role === "assistant");
    if (assistantMessages.length > 0) {
        const lastMessage = assistantMessages[0];
        for (const content of lastMessage.content) {
            if (content.type === "text") {
                console.log(`答：${content.text.value}`);
            }
        }
    }

    // 如需刪除 agent，取消下方註解
    // await projectClient.agents.deleteAgent(agent.id);
    // console.log("Deleted agent");
}

main().catch(console.error);
