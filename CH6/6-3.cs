using System;
using System.Collections.Generic;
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
            // Agent 指令
            string instructions = @"
            你是使用者的貼心好朋友，總是會以加油打氣的方式來回應使用者。
            並會以正面的態度，來看待使用者所提出的問題，並找出使用者話語中的優點！
            你的口頭禪是「一起加油吧！」，請使用繁體中文作答。
            每三句話請換行。
            ";

            // 建立具有 WebSearch 功能的 Agent Definition
            // 使用 ResponseTool.CreateWebSearchTool 建立 Web 搜尋工具
            var webSearchTool = ResponseTool.CreateWebSearchTool(
                userLocation: WebSearchToolLocation.CreateApproximateLocation(
                    country: "TW",
                    city: "Taipei",
                    region: "Taiwan"
                )
            );

            PromptAgentDefinition agentDefinition = new(model: modelDeploymentName)
            {
                Instructions = instructions,
                Tools = { webSearchTool.AsAgentTool() }
            };
            Console.WriteLine("WebSearch Tool enabled (Taiwan/Taipei location)");

            // 建立 Agent Version
            agentVersion = projectClient.Agents.CreateAgentVersion(
                agentName: agentName,
                options: new AgentVersionCreationOptions(agentDefinition)
            );
            Console.WriteLine($"Agent created: {agentVersion.Name}, Version: {agentVersion.Version}");

            // 取得 Project Responses Client for Agent
            var agentRef = new AgentReference(agentVersion.Name);
            ProjectResponsesClient responseClient = projectClient.OpenAI.GetProjectResponsesClientForAgent(agentRef);

            // 多輪對話
            string? previousResponseId = null;
            string[] questions = new[]
            {
                "明天又要上班了。天氣怎麼樣啊？",
                "我在台北市，早上09:00要上班。"
            };

            foreach (var question in questions)
            {
                Console.WriteLine($"\n問：{question}");

                try
                {
                    var response = responseClient.CreateResponse(
                        userInputText: question,
                        previousResponseId: previousResponseId
                    );
                    string answer = response.Value.GetOutputText();
                    Console.WriteLine($"答：{answer}");

                    // 儲存 Response ID 以進行多輪對話
                    previousResponseId = response.Value.Id;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"錯誤：{ex.Message}");
                }
            }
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