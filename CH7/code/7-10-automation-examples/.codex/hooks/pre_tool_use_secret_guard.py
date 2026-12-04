from __future__ import annotations

import json
import re
import sys
from typing import Any


SECRET_PATTERNS = [
    re.compile(r"\bsk-(?:proj-|svcacct-)?[A-Za-z0-9_-]{20,}\b"),
    re.compile(r"\bAKIA[0-9A-Z]{16}\b"),
]


def extract_command(payload: dict[str, Any]) -> str:
    tool_input = payload.get("tool_input", {})
    if not isinstance(tool_input, dict):
        return ""
    command = tool_input.get("command", "")
    return command if isinstance(command, str) else ""


def contains_secret(command: str) -> bool:
    return any(pattern.search(command) for pattern in SECRET_PATTERNS)


def main() -> None:
    payload = json.load(sys.stdin)
    command = extract_command(payload)

    if contains_secret(command):
        result = {
            "hookSpecificOutput": {
                "hookEventName": "PreToolUse",
                "permissionDecision": "deny",
                "permissionDecisionReason": "已阻擋可能含有 API key 或雲端憑證的工具呼叫。",
            }
        }
        print(json.dumps(result, ensure_ascii=False))
        return

    print("{}")


if __name__ == "__main__":
    main()
