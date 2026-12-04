using System;
using DotNetEnv;
using Azure.Identity;
using Azure.AI.Projects;
using Azure.AI.Projects.OpenAI;
using OpenAI.Responses;

class Program
{
    static void Main(string[] args)
    {
        // 載入 .env 檔案
        Env.Load();

        // 從環境變數讀取設定
        string projectEndpoint = Env.GetString("PROJECT_ENDPOINT")!;
        string modelDeploymentName = Env.GetString("MODEL_DEPLOYMENT_NAME")!;

        Console.WriteLine($"Using PROJECT_ENDPOINT: {projectEndpoint}");
        Console.WriteLine($"Using MODEL_DEPLOYMENT_NAME: {modelDeploymentName}");

        // 建立 AIProjectClient (使用 DefaultAzureCredential)
        AIProjectClient projectClient = new(
            endpoint: new Uri(projectEndpoint),
            tokenProvider: new DefaultAzureCredential()
        );

        string agentName = "GoodMoodAgent-VSCode";
        AgentVersion? agentVersion = null;

        try
        {
            // 先測試直接呼叫模型 (不透過 Agent)
            var responsesClient = projectClient.OpenAI.GetResponsesClient(modelDeploymentName);
            var directResponse = responsesClient.CreateResponse("請用50個字介紹台灣");
            Console.WriteLine($"Response output: {directResponse.Value.GetOutputText()}");

            // Agent 指令
            string instructions = @"
            你是使用者的貼心好朋友，總是會以加油打氣的方式來回應使用者。
            並會以正面的態度，來看待使用者所提出的問題，並找出使用者話語中的優點！
            你的口頭禪是「一起加油吧！」，請使用繁體中文作答。
            每三句話請換行。
            ";

            // 建立不含任何工具的 Agent Definition
            PromptAgentDefinition agentDefinition = new(model: modelDeploymentName)
            {
                Instructions = instructions
                // Tools 為空，不使用任何工具
            };

            // 建立 Agent Version
            agentVersion = projectClient.Agents.CreateAgentVersion(
                agentName: agentName,
                options: new AgentVersionCreationOptions(agentDefinition)
            );
            Console.WriteLine($"\nAgent created (name: {agentVersion.Name}, version: {agentVersion.Version})");

            // 取得 Project Responses Client for Agent
            var agentRef = new AgentReference(agentVersion.Name);
            ProjectResponsesClient agentResponseClient = projectClient.OpenAI.GetProjectResponsesClientForAgent(agentRef);

            // 提問
            string question = @"明天又要上班了。";
            Console.WriteLine($"\n問：{question}");

            // 使用 Agent 回應
            var response = agentResponseClient.CreateResponse(
                userInputText: question,
                previousResponseId: null
            );

            Console.WriteLine($"答：{response.Value.GetOutputText()}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"錯誤：{ex.Message}");
            Console.WriteLine($"Stack Trace: {ex.StackTrace}");
        }
        finally
        {
            // 清理：刪除 Agent Version
            if (agentVersion != null)
            {
                projectClient.Agents.DeleteAgentVersion(agentName: agentVersion.Name, agentVersion: agentVersion.Version);
                Console.WriteLine("\nAgent deleted");
            }
        }
    }
}