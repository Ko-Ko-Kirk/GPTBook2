from __future__ import annotations

import os
import re
from typing import Protocol

from fastapi import Depends, FastAPI, HTTPException
from openai import OpenAI
from pydantic import BaseModel, Field, field_validator


DEFAULT_MODEL = "gpt-5.6-luna"
MAX_INPUT_CHARACTERS = 10_000
TOKEN_PATTERN = re.compile(
    r"[\u3400-\u4DBF\u4E00-\u9FFF\uF900-\uFAFF"
    r"\U00020000-\U0002EE5F\U0002F800-\U0002FA1F"
    r"\U00030000-\U0003347F]"
    r"|[A-Za-z0-9]+(?:['-][A-Za-z0-9]+)*"
)


class SummaryRequest(BaseModel):
    text: str = Field(min_length=1, max_length=MAX_INPUT_CHARACTERS)

    @field_validator("text")
    @classmethod
    def reject_whitespace_only(cls, value: str) -> str:
        if not value.strip():
            raise ValueError("text 不可全為空白。")
        return value


class SummaryResponse(BaseModel):
    summary: str
    input_characters: int
    estimated_word_count: int


class Summarizer(Protocol):
    def summarize(self, text: str) -> str: ...


class SummarizerConfigurationError(RuntimeError):
    def __init__(self, detail: str) -> None:
        super().__init__(detail)
        self.detail = detail


class OpenAISummarizer:
    def __init__(self, client: OpenAI | None = None, model: str | None = None) -> None:
        self.client = client
        self.model = model or os.getenv("OPENAI_MODEL") or DEFAULT_MODEL

    def summarize(self, text: str) -> str:
        if self.client is None:
            if not os.getenv("OPENAI_API_KEY"):
                raise SummarizerConfigurationError("摘要服務尚未設定。")
            try:
                self.client = OpenAI()
            except Exception as exc:
                raise SummarizerConfigurationError("摘要服務初始化失敗。") from exc

        response = self.client.responses.create(
            model=self.model,
            instructions=(
                "你是臺灣繁體中文摘要助理。"
                "請保留原文主旨與重要事實，以一段簡潔文字回答，不要使用簡體中文。"
            ),
            input=text,
            reasoning={"effort": "low"},
            text={"verbosity": "low"},
            max_output_tokens=500,
        )

        if response.status != "completed":
            details = getattr(response, "incomplete_details", None)
            error = getattr(response, "error", None)
            reason = (
                getattr(details, "reason", None)
                or getattr(error, "code", None)
                or "unknown"
            )
            raise RuntimeError(
                f"OpenAI response not completed: {response.status} ({reason})"
            )

        summary = response.output_text.strip()
        if not summary:
            raise RuntimeError("OpenAI API 沒有回傳摘要文字。")
        return summary


def estimate_word_count(text: str) -> int:
    """Count Han characters and contiguous ASCII Latin/digit tokens."""
    return len(TOKEN_PATTERN.findall(text))


def get_summarizer() -> Summarizer:
    return OpenAISummarizer()


app = FastAPI(title="AI Summary Tool", version="1.0.0")


@app.post("/summarize", response_model=SummaryResponse)
def summarize_text(
    request: SummaryRequest,
    summarizer: Summarizer = Depends(get_summarizer),
) -> SummaryResponse:
    try:
        summary = summarizer.summarize(request.text)
    except SummarizerConfigurationError as exc:
        raise HTTPException(status_code=503, detail=exc.detail) from exc
    except Exception as exc:
        raise HTTPException(status_code=502, detail="摘要服務暫時無法使用。") from exc

    return SummaryResponse(
        summary=summary,
        input_characters=len(request.text),
        estimated_word_count=estimate_word_count(request.text),
    )
