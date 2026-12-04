from __future__ import annotations

import importlib.util
import json
from pathlib import Path
import subprocess
import sys
from types import ModuleType

import yaml


ROOT = Path(__file__).resolve().parents[1]
HOOK_PATH = ROOT / ".codex" / "hooks" / "pre_tool_use_secret_guard.py"


def load_hook() -> ModuleType:
    spec = importlib.util.spec_from_file_location("secret_guard", HOOK_PATH)
    if spec is None or spec.loader is None:
        raise RuntimeError("Hook module could not be loaded.")
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def test_extracts_supported_command() -> None:
    hook = load_hook()
    payload = {"tool_input": {"command": "uv run pytest -q"}}

    assert hook.extract_command(payload) == "uv run pytest -q"


def test_safe_command_is_allowed() -> None:
    hook = load_hook()

    assert hook.contains_secret("uv run pytest -q") is False

    completed = subprocess.run(
        [sys.executable, str(HOOK_PATH)],
        input=json.dumps({"tool_input": {"command": "uv run pytest -q"}}),
        text=True,
        capture_output=True,
        check=False,
    )

    assert completed.returncode == 0
    assert json.loads(completed.stdout) == {}


def test_openai_key_shape_is_blocked() -> None:
    hook = load_hook()

    fake_key = "sk-" + "proj-" + "x" * 30

    assert hook.contains_secret(f"export OPENAI_API_KEY={fake_key}") is True

    completed = subprocess.run(
        [sys.executable, str(HOOK_PATH)],
        input=json.dumps(
            {"tool_input": {"command": f"export OPENAI_API_KEY={fake_key}"}}
        ),
        text=True,
        capture_output=True,
        check=False,
    )
    output = json.loads(completed.stdout)["hookSpecificOutput"]

    assert completed.returncode == 0
    assert output["hookEventName"] == "PreToolUse"
    assert output["permissionDecision"] == "deny"


def test_apply_patch_command_is_scanned() -> None:
    hook = load_hook()
    fake_key = "sk-" + "proj-" + "x" * 30
    payload = {
        "tool_name": "apply_patch",
        "tool_input": {"command": f"*** Begin Patch\n+{fake_key}\n*** End Patch"},
    }

    assert hook.contains_secret(hook.extract_command(payload)) is True


def test_aws_access_key_shape_is_blocked() -> None:
    hook = load_hook()

    assert hook.contains_secret("AKIA" + "A" * 16) is True


def test_hooks_config_matches_current_schema(tmp_path: Path) -> None:
    config = json.loads((ROOT / ".codex" / "hooks.json").read_text())
    handler = config["hooks"]["PreToolUse"][0]
    command_hook = handler["hooks"][0]

    assert handler["matcher"] == "Bash|Write|Edit"
    assert command_hook["type"] == "command"
    assert command_hook["timeout"] == 30
    assert "git rev-parse --show-toplevel" in command_hook["command"]

    repo = tmp_path / "repo"
    nested = repo / "src" / "nested"
    target_hook = repo / ".codex" / "hooks" / HOOK_PATH.name
    nested.mkdir(parents=True)
    target_hook.parent.mkdir(parents=True)
    target_hook.write_text(HOOK_PATH.read_text())
    subprocess.run(
        ["git", "init", "--quiet", str(repo)],
        text=True,
        capture_output=True,
        check=True,
    )
    completed = subprocess.run(
        ["/bin/sh", "-c", command_hook["command"]],
        cwd=nested,
        input=json.dumps({"tool_input": {"command": "uv run pytest -q"}}),
        text=True,
        capture_output=True,
        check=False,
    )

    assert completed.returncode == 0
    assert json.loads(completed.stdout) == {}


def test_workflow_keeps_untrusted_output_on_a_new_runner() -> None:
    workflow_path = ROOT / ".github" / "workflows" / "codex-readonly-review.yml"
    workflow = yaml.safe_load(workflow_path.read_text())
    jobs = workflow["jobs"]
    review_steps = jobs["review"]["steps"]
    checkout_step = review_steps[0]
    fetch_step = review_steps[1]
    codex_inputs = review_steps[-1]["with"]
    prompt = codex_inputs["prompt"]

    assert workflow["permissions"] == {"contents": "read"}
    assert jobs["review"]["if"] == (
        "github.event.pull_request.head.repo.full_name == github.repository"
    )
    assert checkout_step["uses"] == (
        "actions/checkout@93cb6efe18208431cddfb8368fd83d5badbf9bfd"
    )
    assert checkout_step["with"]["persist-credentials"] is False
    assert "pull_request.base.sha" in fetch_step["env"]["BASE_SHA"]
    assert "pull_request.head.sha" in fetch_step["env"]["HEAD_SHA"]
    assert '"$BASE_SHA"' in fetch_step["run"]
    assert '"$HEAD_SHA"' in fetch_step["run"]
    assert review_steps[-1]["uses"] == (
        "openai/codex-action@b11346a6fa031e2e164ab4b7c7ea201afffd7d59"
    )
    assert codex_inputs["openai-api-key"] == "${{ secrets.OPENAI_API_KEY }}"
    assert codex_inputs["codex-version"] == "0.144.5"
    assert codex_inputs["model"] == "gpt-5.6-luna"
    assert codex_inputs["effort"] == "high"
    assert "prompt" in codex_inputs
    assert "prompt-file" not in codex_inputs
    assert "git diff --merge-base" in prompt
    assert "pull_request.base.sha" in prompt
    assert "pull_request.head.sha" in prompt
    assert "pull_request.title" not in prompt
    assert "pull_request.body" not in prompt
    assert codex_inputs["permission-profile"] == ":read-only"
    assert "sandbox" not in codex_inputs
    assert codex_inputs["safety-strategy"] == "drop-sudo"
    assert jobs["review"]["outputs"]["final-message"] == (
        "${{ steps.run_codex.outputs.final-message }}"
    )
    assert jobs["publish"]["needs"] == "review"
    assert jobs["publish"]["permissions"] == {}
    assert "OPENAI_API_KEY" not in json.dumps(jobs["publish"])
    assert jobs["publish"]["steps"][-1]["uses"] == (
        "actions/upload-artifact@ea165f8d65b6e75b540449e92b4886f43607fa02"
    )
