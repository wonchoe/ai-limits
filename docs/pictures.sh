#!/bin/bash
# pictures.sh: draws the pictures of the README with invented accounts. Run install.sh first.
set -e
cd "$(dirname "$0")"
app=$(wslpath "$(cd /mnt/c && cmd.exe /c 'echo %LOCALAPPDATA%' 2>/dev/null | tr -d '\r')")/AiLimits
python3 - > "$app/demo.json" <<'P'
import json, time
now = int(time.time()); H = 3600; D = 24 * H
def w(minutes, used, left): return {"minutes": minutes, "used": used, "resets": now + left + 90, "label": None}
def a(service, name, plan, *windows, dir=None):
    dir = dir or "." + service.lower()
    own = dir != "." + service.lower(); program, variable = {"Claude": ("claude", "CLAUDE_CONFIG_DIR"), "Codex": ("codex", "CODEX_HOME"), "Gemini": ("agy", "HOME")}[service]
    return {"command": "%s=~/%s %s" % (variable, dir, program) if own else program, "short": dir[1:] if own and service != "Gemini" else None, "place": "WSL", "service": service, "email": name + "@example.com", "plan": plan, "dir": dir, "where": ["WSL"], "asof": now, "windows": windows}
print(json.dumps({"at": now, "accounts": [
    a("Claude", "work", "Ultra", w(10080, 42, 3 * D + 6 * H)), a("Claude", "personal", "Pro", w(300, 93, 1 * H + 24 * 60), w(10080, 61, 2 * D), dir=".claude-personal"),
    a("Codex", "work", "Plus", w(10080, 18, 5 * D + 2 * H)), a("Codex", "side-project", "Plus", w(10080, 0, 7 * D), w(300, 0, 5 * H), dir=".codex-side-project"),
    a("Gemini", "personal", None, w(10080, 67, 1 * D + 9 * H)), a("Gemini", "work", None, w(10080, 0.6, 4 * D + 20 * H), dir=".gemini-work")]}))
P
cd "$app"
./AiLimits.exe --picture cards.png cards demo.json en
./AiLimits.exe --picture strip.png strip demo.json en
./AiLimits.exe --picture add.png add demo.json en
./AiLimits.exe --picture howto.png howto demo.json en
./AiLimits.exe --picture cards-uk.png cards demo.json uk
cd - >/dev/null; mv "$app"/{cards,strip,add,howto,cards-uk}.png .; rm "$app/demo.json"
