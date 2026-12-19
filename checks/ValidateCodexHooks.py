"""Check a Frostwing hooks.json test copy with Codex app-server. Never grant trust."""
import argparse
import json
import os
from pathlib import Path, PureWindowsPath
import queue
import re
import shutil
import subprocess
import sys
import tempfile
import threading
import time

EVENTS = (
    "UserPromptSubmit", "PreToolUse", "PostToolUse", "PermissionRequest",
    "SubagentStart", "SubagentStop", "Stop", "Interrupt", "SessionEnd",
)


class Invalid(Exception):
    """An error safe to report without printing command lines or local paths."""


def sandbox_env(root):
    # Never inherit login tokens, config overrides or Codex session variables.
    allow = ("SystemRoot", "WINDIR", "COMSPEC", "SystemDrive", "PATHEXT",
             "PATH", "ProgramFiles", "ProgramFiles(x86)", "ProgramW6432",
             "PROCESSOR_ARCHITECTURE", "NUMBER_OF_PROCESSORS")
    env = {key: os.environ[key] for key in allow if key in os.environ}
    for name, leaf in (
            ("CODEX_HOME", "codex"), ("HOME", "profile"), ("USERPROFILE", "profile"),
            ("APPDATA", "roaming"), ("LOCALAPPDATA", "local"), ("ProgramData", "data"),
            ("XDG_CONFIG_HOME", "config"), ("XDG_CACHE_HOME", "cache"),
            ("XDG_STATE_HOME", "state"), ("XDG_DATA_HOME", "share"),
            ("TMP", "temp"), ("TEMP", "temp"), ("TMPDIR", "temp")):
        folder = root / leaf
        folder.mkdir(exist_ok=True)
        env[name] = str(folder)
    env["NO_COLOR"] = "1"
    return env


def read_output(stream, inbox):
    try:
        for line in stream:
            inbox.put(line)
    except (OSError, ValueError):
        pass
    finally:
        inbox.put(None)


def rpc(proc, cwd):
    inbox = queue.Queue()
    reader = threading.Thread(target=read_output, args=(proc.stdout, inbox), daemon=True)
    reader.start()
    deadline = time.monotonic() + 20

    def send(message):
        proc.stdin.write(json.dumps(message).encode("utf-8") + b"\n")
        proc.stdin.flush()

    def receive(number, method):
        while True:
            try:
                line = inbox.get(timeout=max(0, deadline-time.monotonic()))
            except queue.Empty:
                raise Invalid(method + " timed out")
            if not line:
                raise Invalid("app-server stopped before " + method + " replied")
            response = json.loads(line)
            if response.get("id") != number or "method" in response:
                continue
            if "result" not in response:
                code = response.get("error", {}).get("code")
                raise Invalid(method + " failed" + (" (%d)" % code if type(code) is int else ""))
            return response["result"]

    # This is the entire RPC allowlist. Never start a thread, run a task,
    # approve a request or call a hook/config mutation endpoint.
    send({"id": 1, "method": "initialize", "params": {
        "clientInfo": {"name": "frostwing_check", "title": "Frostwing", "version": "6.0.0"},
        "capabilities": {"experimentalApi": True}}})
    receive(1, "initialize")
    send({"method": "initialized", "params": {}})
    send({"id": 2, "method": "hooks/list", "params": {"cwds": [str(cwd)]}})
    return receive(2, "hooks/list")


def list_hooks(cli, cwd, env):
    args = [cli, "-c", 'cli_auth_credentials_store="ephemeral"',
            "-c", "analytics.enabled=false", "-c", "check_for_update_on_startup=false",
            "app-server", "--listen", "stdio://"]
    with subprocess.Popen(args, cwd=str(cwd), env=env, stdin=subprocess.PIPE,
                          stdout=subprocess.PIPE, stderr=subprocess.DEVNULL,
                          creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0)) as proc:
        try:
            return rpc(proc, cwd)
        finally:
            try:
                proc.stdin.close()
            except OSError:
                pass
            try:
                proc.wait(timeout=2)
            except subprocess.TimeoutExpired:
                proc.kill()
                proc.wait(timeout=3)


def unique_object(pairs):
    out = dict(pairs)
    if len(pairs) != len(out):
        raise Invalid("duplicate key in hooks.json")
    return out


def helper_command(value):
    """Recognize the registered helper without resolving or running its path."""
    if not isinstance(value, str):
        return False
    quoted = re.fullmatch(r"& '((?:''|[^'\r\n])*)'", value)
    if quoted:
        value = quoted.group(1).replace("''", "'")
    elif not re.fullmatch(r"[\w:\\.~\-]+", value):
        return False
    if not re.match(r"[a-zA-Z]:\\", value):
        return False
    # GetShortPathName may turn the versioned filename into an 8.3 alias.
    filename = PureWindowsPath(value).name
    return bool(re.fullmatch(
        r"(?:Frostwing\.Hook(?:-[a-f0-9]{16})?|FR[A-Z0-9]{0,4}~[1-9][0-9]*)\.exe",
        filename, re.IGNORECASE))


def inspect_copy(path):
    live = [Path.home() / ".codex" / "hooks.json"]
    if os.environ.get("CODEX_HOME"):
        live.append(Path(os.environ["CODEX_HOME"]) / "hooks.json")
    protected = [Path(os.path.abspath(p)) for p in live]
    if path.absolute() in protected or path.is_symlink() or path.resolve() in protected:
        raise Invalid("provide a detached test copy, not a live file or link")
    with path.open("rb") as src:
        raw = src.read(2 * 1024 * 1024 + 1)
    if len(raw) > 2 * 1024 * 1024:
        raise Invalid("test file exceeds 2 MiB")
    try:
        doc = json.loads(raw, object_pairs_hook=unique_object)
    except ValueError:
        raise Invalid("invalid JSON")
    if not isinstance(doc, dict) or not isinstance(doc.get("hooks"), dict):
        raise Invalid("expected a hooks object")
    expected = None
    found = set()
    for name, groups in doc["hooks"].items():
        for group in groups:
            for item in group["hooks"]:
                cmd = item.get("command")
                if not helper_command(cmd):
                    continue
                if name not in EVENTS:
                    raise Invalid("unexpected Frostwing event")
                if name in found:
                    raise Invalid(name + " duplicated")
                if expected is not None and cmd != expected:
                    raise Invalid(name + " points to a different helper")
                if item.get("type") != "command" or group.get("matcher") is not None:
                    raise Invalid(name + " must use an unfiltered command handler")
                if type(item.get("timeout")) is not int or item["timeout"] != 3:
                    raise Invalid(name + " must set timeout=3")
                if item.get("async", False) is not (name != "SessionEnd"):
                    raise Invalid(name + " has incorrect async setting")
                expected = cmd
                found.add(name)
    for name in EVENTS:
        if name not in found:
            raise Invalid(name + " missing Frostwing helper")
    return raw, expected


def verify(result, workspace, source, expected):
    rows = result["data"]
    if len(rows) != 1 or Path(rows[0]["cwd"]) != workspace:
        raise Invalid("unexpected hooks/list workspace")
    row = rows[0]
    if row["errors"] or row["warnings"]:
        raise Invalid("hooks/list returned %d errors, %d warnings" %
                      (len(row["errors"]), len(row["warnings"])))
    names = {n[:1].lower() + n[1:]: n for n in EVENTS}
    seen = set()
    for hook in row["hooks"]:
        if hook.get("command") != expected:
            continue
        event = names.get(hook["eventName"])
        if event is None or event in seen:
            raise Invalid("hooks/list returned a duplicate or unexpected Frostwing hook")
        fields = {
            "source": "user", "handlerType": "command", "matcher": None,
            "timeoutSec": 3, "async": event != "SessionEnd",
            "trustStatus": "untrusted", "enabled": True, "isManaged": False,
        }
        for key, value in fields.items():
            if key not in hook or type(hook[key]) is not type(value) or hook[key] != value:
                raise Invalid("hooks/list " + event + " unexpected " + key)
        if Path(hook["sourcePath"]) != source:
            raise Invalid("hooks/list source outside the temporary CODEX_HOME")
        seen.add(event)
    for name in EVENTS:
        if name not in seen:
            raise Invalid("hooks/list missing " + name + " or mismatched command")
    print("PASS - Codex hooks/list: 9/9 untrusted user hooks; timeout 3s; "
          "8 async; SessionEnd sync; 0 errors; 0 warnings")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("copy", type=Path, help="a generated test copy, never your live configuration")
    args = parser.parse_args()
    raw, expected = inspect_copy(args.copy)
    cli = shutil.which("codex.exe" if os.name == "nt" else "codex")
    if not cli:
        raise Invalid("Codex CLI not found")
    with tempfile.TemporaryDirectory(prefix="codex-verify-", dir=str(Path(__file__).resolve().parent)) as tmp:
        root = Path(tmp)
        env = sandbox_env(root)
        source = Path(env["CODEX_HOME"]) / "hooks.json"
        source.write_bytes(raw)
        workspace = root / "workspace"
        workspace.mkdir()
        result = list_hooks(cli, workspace, env)
        verify(result, workspace, source, expected)


if __name__ == "__main__":
    try:
        main()
    except Invalid as error:
        sys.exit("FAIL - " + str(error))
    except Exception as error:
        sys.exit("FAIL - " + type(error).__name__)
