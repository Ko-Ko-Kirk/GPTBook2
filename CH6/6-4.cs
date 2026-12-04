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
        string? mcpConnectionId = Env.GetString("MSLEARN_MCP_PROJECT_CONNECTION_ID");

        Console.WriteLine($"Using PROJECT_ENDPOINT: {projectEndpoint}");
        Console.WriteLine($"Using MODEL_DEPLOYMENT_NAME: {modelDeploymentName}");

        // 建立 AIProjectClient (使用 DefaultAzureCredential)
        AIProjectClient projectClient = new(
            endpoint: new Uri(projectEndpoint),
            tokenProvider: new DefaultAzureCredential()
        );

        string agentName = "GoodMoodAgent-MCP";
        AgentVersion? agentVersion = null;

        try
        {
            // 建立 Microsoft Learn MCP Tool
            var msLearnTool = ResponseTool.CreateMcpTool(
                serverLabel: "microsoft-learn",
                serverUri: new Uri("https://learn.microsoft.com/api/mcp")
            );

            // 設定 Project Connection ID (如果有的話)
            if (!string.IsNullOrEmpty(mcpConnectionId))
            {
                McpToolExtensions.set_ProjectConnectionId(msLearnTool, mcpConnectionId);
                Console.WriteLine($"MCP Tool enabled with connection: {mcpConnectionId}");
            }
            else
            {
                Console.WriteLine("MCP Tool enabled (no connection ID)");
            }

            // Agent 指令
            string instructions = @"
            你是使用者的貼心好朋友，總是會以加油打氣的方式來回應使用者。
            並會以正面的態度，來看待使用者所提出的問題，並找出使用者話語中的優點！
            如果使用者問到跟Microsoft Learn相關的問題，請使用MCP工具來取得正確答案。
            你的口頭禪是「一起加油吧！」，請使用繁體中文作答。
            每三句話請換行。
            ";

            // 建立具有 MCP Tool 的 Agent Definition
            PromptAgentDefinition agentDefinition = new(model: modelDeploymentName)
            {
                Instructions = instructions,
                Tools = { msLearnTool.AsAgentTool() }
            };

            // 建立 Agent Version
            agentVersion = projectClient.Agents.CreateAgentVersion(
                agentName: agentName,
                options: new AgentVersionCreationOptions(agentDefinition)
            );
            Console.WriteLine($"Agent created (name: {agentVersion.Name}, version: {agentVersion.Version})");

            // 取得 Project Responses Client for Agent
            var agentRef = new AgentReference(agentVersion.Name);
            ProjectResponsesClient responseClient = projectClient.OpenAI.GetProjectResponsesClientForAgent(agentRef);

            // 提問
            string question = @"
            好想要開發AI Agent! 
            在Microsoft Learn有什麼相關的課程可以學習嗎？
            ";
            Console.WriteLine($"\n問：{question}");

            // 發送請求，會觸發 MCP Tool
            var response = responseClient.CreateResponse(
                userInputText: question,
                previousResponseId: null
            );

            // 循環處理 MCP 審批請求，直到獲得最終回答
            string? previousResponseId = response.Value.Id;
            int maxIterations = 10;
            int iteration = 0;

            while (iteration < maxIterations)
            {
                iteration++;
                Console.WriteLine($"\n--- 迭代 {iteration} ---");
                Console.WriteLine($"Response Status: {response.Value.Status}");
                Console.WriteLine($"Output Items Count: {response.Value.OutputItems.Count}");

                // 檢查是否有 MCP 審批請求
                var approvalResponses = new List<ResponseItem>();
                foreach (var item in response.Value.OutputItems)
                {
                    Console.WriteLine($"  Item Type: {item.GetType().Name}");

                    // 如果是 MCP 審批請求，自動批准
                    if (item is McpToolCallApprovalRequestItem approvalRequest)
                    {
                        Console.WriteLine($"  MCP Approval Request: {approvalRequest.ServerLabel}");
                        approvalResponses.Add(new McpToolCallApprovalResponseItem(
                            approvalRequestId: approvalRequest.Id,
                            approved: true
                        ));
                    }
                }

                // 取得輸出文字
                string outputText = response.Value.GetOutputText();

                // 如果沒有審批請求且有輸出文字，表示完成
                if (approvalResponses.Count == 0)
                {
                    if (!string.IsNullOrEmpty(outputText))
                    {
                        Console.WriteLine($"\n答：{outputText}");
                    }
                    else
                    {
                        Console.WriteLine("\n（無輸出文字）");
                    }
                    break;
                }

                // 發送審批回應
                Console.WriteLine($"\n發送 {approvalResponses.Count} 個 MCP 審批回應...");
                response = responseClient.CreateResponse(
                    inputItems: approvalResponses,
                    previousResponseId: previousResponseId
                );
                previousResponseId = response.Value.Id;
            }

            if (iteration >= maxIterations)
            {
                Console.WriteLine("達到最大迭代次數，停止處理。");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"錯誤：{ex.Message}");
            if (ex.Message.Contains("mcp") || ex.Message.Contains("MCP"))
            {
                Console.WriteLine("MCP 工具設定可能有問題，請確認 Connection ID 已正確設定。");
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