from collections.abc import Iterator
from types import SimpleNamespace

import pytest
from fastapi.testclient import TestClient

import app as app_module
from app import OpenAISummarizer, app, estimate_word_count, get_summarizer


class FakeSummarizer:
    def __init__(self) -> None:
        self.calls: list[str] = []

    def summarize(self, text: str) -> str:
        self.calls.append(text)
        return f"測試摘要：{text[:8]}"


class FailingSummarizer:
    def summarize(self, text: str) -> str:
        raise RuntimeError("模擬上游錯誤")


class FakeResponses:
    def __init__(self, response: SimpleNamespace) -> None:
        self.response = response
        self.last_request: dict[str, object] = {}

    def create(self, **kwargs: object) -> SimpleNamespace:
        self.last_request = kwargs
        return self.response


class FakeOpenAI:
    def __init__(self, response: SimpleNamespace) -> None:
        self.responses = FakeResponses(response)


@pytest.fixture
def client() -> Iterator[TestClient]:
    app.dependency_overrides[get_summarizer] = lambda: FakeSummarizer()
    with TestClient(app) as test_client:
        yield test_client
    app.dependency_overrides.clear()


def test_summarize_success(
    client: TestClient,
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    response = client.post("/summarize", json={"text": "Codex 可以協助修改程式與執行測試。"})

    assert response.status_code == 200
    assert response.json() == {
        "summary": "測試摘要：Codex 可以",
        "input_characters": 20,
        "estimated_word_count": 14,
    }

    sdk_response = SimpleNamespace(
        status="completed",
        output_text="  真實 SDK 邊界摘要  ",
        incomplete_details=None,
        error=None,
    )
    fake_openai = FakeOpenAI(sdk_response)
    summarizer = OpenAISummarizer(client=fake_openai, model="gpt-5.6-luna")

    assert summarizer.summarize("待摘要內容") == "真實 SDK 邊界摘要"
    assert fake_openai.responses.last_request["model"] == "gpt-5.6-luna"
    assert fake_openai.responses.last_request["input"] == "待摘要內容"
    assert fake_openai.responses.last_request["reasoning"] == {"effort": "low"}
    assert fake_openai.responses.last_request["text"] == {"verbosity": "low"}
    assert fake_openai.responses.last_request["max_output_tokens"] == 500

    monkeypatch.setenv("OPENAI_MODEL", "gpt-5.6-terra")
    env_openai = FakeOpenAI(sdk_response)
    env_summarizer = OpenAISummarizer(client=env_openai)

    assert env_summarizer.summarize("環境變數覆寫測試") == "真實 SDK 邊界摘要"
    assert env_openai.responses.last_request["model"] == "gpt-5.6-terra"


def test_rejects_empty_or_whitespace_text(client: TestClient) -> None:
    for text in ["", "   ", "\n\t"]:
        response = client.post("/summarize", json={"text": text})

        assert response.status_code == 422


def test_validation_errors_return_422_before_api_configuration(
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    monkeypatch.delenv("OPENAI_API_KEY", raising=False)
    app.dependency_overrides.clear()

    with TestClient(app) as test_client:
        for payload in [{}, {"text": 123}, {"text": "   "}]:
            response = test_client.post("/summarize", json=payload)
            assert response.status_code == 422


def test_rejects_text_over_10000_characters(client: TestClient) -> None:
    accepted = client.post("/summarize", json={"text": "文" * 10_000})
    rejected = client.post("/summarize", json={"text": "文" * 10_001})

    assert accepted.status_code == 200
    assert accepted.json()["input_characters"] == 10_000
    assert rejected.status_code == 422


def test_input_characters_keeps_spaces_and_punctuation(client: TestClient) -> None:
    text = "AI 摘要，OK！"

    response = client.post("/summarize", json={"text": text})

    assert response.status_code == 200
    assert response.json()["input_characters"] == len(text)


def test_upstream_failure_returns_502(client: TestClient) -> None:
    app.dependency_overrides[get_summarizer] = lambda: FailingSummarizer()

    response = client.post("/summarize", json={"text": "需要摘要的內容"})

    assert response.status_code == 502
    assert response.json() == {"detail": "摘要服務暫時無法使用。"}
    assert "需要摘要的內容" not in response.text

    rejected_responses = [
        SimpleNamespace(
            status="incomplete",
            output_text="不應採用",
            incomplete_details=SimpleNamespace(reason="max_output_tokens"),
            error=None,
        ),
        SimpleNamespace(
            status="failed",
            output_text="不應採用",
            incomplete_details=None,
            error=SimpleNamespace(code="server_error"),
        ),
        SimpleNamespace(
            status="cancelled",
            output_text="不應採用",
            incomplete_details=None,
            error=None,
        ),
        SimpleNamespace(
            status="completed",
            output_text="   ",
            incomplete_details=None,
            error=None,
        ),
    ]
    for sdk_response in rejected_responses:
        with pytest.raises(RuntimeError):
            OpenAISummarizer(client=FakeOpenAI(sdk_response)).summarize("待摘要內容")


def test_missing_api_key_returns_503(monkeypatch: pytest.MonkeyPatch) -> None:
    monkeypatch.delenv("OPENAI_API_KEY", raising=False)
    app.dependency_overrides.clear()

    with TestClient(app, raise_server_exceptions=False) as test_client:
        response = test_client.post("/summarize", json={"text": "需要摘要的內容"})

    assert response.status_code == 503
    assert response.json() == {"detail": "摘要服務尚未設定。"}

    monkeypatch.setenv("OPENAI_API_KEY", "test-only-key")

    def fail_to_initialize_client() -> None:
        raise RuntimeError("模擬 client 初始化錯誤")

    monkeypatch.setattr(app_module, "OpenAI", fail_to_initialize_client)
    with TestClient(app, raise_server_exceptions=False) as test_client:
        response = test_client.post("/summarize", json={"text": "需要摘要的內容"})

    assert response.status_code == 503
    assert response.json() == {"detail": "摘要服務初始化失敗。"}


def test_estimated_word_count_for_mixed_text() -> None:
    assert estimate_word_count("Codex 幫我 review 2 files。") == 6
    assert estimate_word_count("𠀀﨑\U0002EBF0\U0002F800\U000323B0") == 5
