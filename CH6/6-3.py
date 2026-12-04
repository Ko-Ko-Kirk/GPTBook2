import os
from dotenv import load_dotenv
from azure.identity import DefaultAzureCredential
from azure.ai.projects import AIProjectClient
from azure.ai.projects.models import (
    PromptAgentDefinition,
    WebSearchPreviewTool,
)

load_dotenv()

print(f"Using PROJECT_ENDPOINT: {os.environ['PROJECT_ENDPOINT']}")
print(f"Using MODEL_DEPLOYMENT_NAME: {os.environ['MODEL_DEPLOYMENT_NAME']}")

project_client = AIProjectClient(
    endpoint=os.environ["PROJECT_ENDPOINT"],
    credential=DefaultAzureCredential(),
)

agent_name = "GoodMoodAgent-VSCode"
openai_client = project_client.get_openai_client()

response = openai_client.responses.create(
    model=os.environ["MODEL_DEPLOYMENT_NAME"],
    input="請用50個字介紹台灣",
)
print(f"Response output: {response.output_text}")


instructions = """
你是使用者的貼心好朋友，總是會以加油打氣的方式來回應使用者。
並會以正面的態度，來看待使用者所提出的問題，並找出使用者話語中的優點！
你的口頭禪是「一起加油吧！」，請使用繁體中文作答。
每三句話請換行。
"""

# Create a new version Foundry Agent
agent = project_client.agents.create_version(
    agent_name=agent_name,
    definition=PromptAgentDefinition(
        model=os.environ["MODEL_DEPLOYMENT_NAME"],
        instructions=instructions,
        # tools=[],
        tools=[WebSearchPreviewTool()],
    ),
)

question = """
明天又要上班了。天氣怎麼樣啊？
"""

print(f"問：{question}")

# Optional Step: Create a conversation to use with the agent
conversation = openai_client.conversations.create()
# print(f"Created conversation (id: {conversation.id})")

# Chat with the agent to answer questions
response = openai_client.responses.create(
    conversation=conversation.id,  # Optional conversation context for multi-turn
    extra_body={"agent": {"name": agent_name, "type": "agent_reference"}},
    input=question,
)
print(f"答：{response.output_text}")

question2 = """
我在台北市，早上09:00要上班。
"""

print(f"問：{question2}")

# Chat with the agent to answer questions
response2 = openai_client.responses.create(
    conversation=conversation.id,  # Optional conversation context for multi-turn
    extra_body={"agent": {"name": agent_name, "type": "agent_reference"}},
    input=question2,
)
print(f"答：{response2.output_text}")


# Uncomment these lines to delete the agent when done
# project_client.agents.delete_agent(agent.id)
# print("Deleted agent")
