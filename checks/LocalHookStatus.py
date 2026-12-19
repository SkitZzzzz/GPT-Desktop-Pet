"""Read only the Frostwing entries reported by this user's Codex app-server.
No editing, no approval, no tasks. Do not print commands, credentials, or paths.
"""
import os
from pathlib import Path
import shutil
import sys
from collections import Counter

sys.path.insert(0, str(Path(__file__).absolute().parent))
from ValidateCodexHooks import EVENTS, Invalid, helper_command, list_hooks


def run(workspace):
    cli = shutil.which("codex.exe" if os.name == "nt" else "codex")
    if not cli:
        raise Invalid("Codex CLI not found")
    env = os.environ.copy()
    home = Path(env.get("CODEX_HOME") or Path.home() / ".codex").resolve()
    # hooks/list is the only query after initialize. Use the current home.
    env["CODEX_HOME"] = str(home)
    result = list_hooks(cli, workspace, env)
    rows = result.get("data", [])
    if len(rows) != 1:
        raise Invalid("unexpected workspace count")
    row = rows[0]
    print("Hook sources inspected. Errors:", len(row["errors"]), "warnings:", len(row["warnings"]))
    statuses, found = Counter(), set()
    for h in row["hooks"]:
        if not helper_command(h.get("command")) or h.get("source") != "user":
            continue
        event = h["eventName"][0].upper() + h["eventName"][1:]
        if event not in EVENTS:
            continue
        state = h["trustStatus"] if h.get("enabled") else "disabled"
        statuses[state] += 1
        found.add(event)
        print(event, state, "async" if h.get("async") else "sync")
    print("Frostwing events found:", len(found), "of", len(EVENTS), dict(statuses))
    if found != set(EVENTS):
        print("Missing:", sorted(set(EVENTS) - found))


if __name__ == "__main__":
    try:
        run(Path(sys.argv[1] if len(sys.argv) > 1 else os.getcwd()).resolve(strict=True))
    except Invalid as exc:
        sys.exit("Status unavailable: " + str(exc))
    except Exception as exc:
        sys.exit("Status unavailable: " + type(exc).__name__)
