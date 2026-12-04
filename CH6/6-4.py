import os
from dotenv import load_dotenv
from azure.identity import DefaultAzureCredential
from azure.ai.projects import AIProjectClient
from azure.ai.projects.models import PromptAgentDefinition, MCPTool

load_dotenv()

endpoint = os.environ["PROJECT_ENDPOINT"]

print(f"Using PROJECT_ENDPOINT: {os.environ['PROJECT_ENDPOINT']}")
print(f"Using MODEL_DEPLOYMENT_NAME: {os.environ['MODEL_DEPLOYMENT_NAME']}")

project_client = AIProjectClient(
    endpoint=os.environ["PROJECT_ENDPOINT"],
    credential=DefaultAzureCredential(),
)

agent_name = "GoodMoodAgent-MCP"
openai_client = project_client.get_openai_client()


# [START tool_declaration]
ms_learn_tool = MCPTool(
    server_label="microsoft-learn",
    server_url="https://learn.microsoft.com/api/mcp",
    require_approval="never",
    project_connection_id=os.environ["MSLEARN_MCP_PROJECT_CONNECTION_ID"],
)
# [END tool_declaration]

instructions = """
你是使用者的貼心好朋友，總是會以加油打氣的方式來回應使用者。
並會以正面的態度，來看待使用者所提出的問題，並找出使用者話語中的優點！
如果使用者問到跟Microsoft Learn相關的問題，請使用MCP工具來取得正確答案。
你的口頭禪是「一起加油吧！」，請使用繁體中文作答。
每三句話請換行。
"""

# Create a prompt agent with MCP tool capabilities
agent = project_client.agents.create_version(
    agent_name=agent_name,
    definition=PromptAgentDefinition(
        model=os.environ["MODEL_DEPLOYMENT_NAME"],
        instructions=instructions,
        tools=[ms_learn_tool],
    ),
)
print(f"Agent created (id: {agent.id}, name: {agent.name}, version: {agent.version})")

# Create a conversation to maintain context across multiple interactions
conversation = openai_client.conversations.create()
print(f"Created conversation (id: {conversation.id})")

question = """
好想要開發AI Agent! 
在Microsoft Learn有什麼相關的課程可以學習嗎？
"""
print(f"問：{question}")
# Send initial request that will trigger the MCP tool
response = openai_client.responses.create(
    conversation=conversation.id,
    input=question,
    extra_body={"agent": {"name": agent.name, "type": "agent_reference"}},
)

print(f"Response: {response.output_text}")


# Clean up resources by deleting the agent version
# This prevents accumulation of unused agent versions in your project
# project_client.agents.delete_version(
#     agent_name=agent.name, agent_version=agent.version
# )
# print("Agent deleted")
