#!/usr/bin/env python3
"""Finds every AI CLI that is logged in on this computer (WSL and Windows) and prints its limits as JSON.

Nothing is configured: a new login in a folder of its own (~/.claude-third, ~/.codex-c ...) is found by itself.
The programs themselves are asked, so the files with the logins are never opened, only looked for.
A new kind of CLI: write a find_... and an ask_... function and add them to KINDS.
"""
import glob, json, os, re, shlex, shutil, subprocess, sys, threading, time
from concurrent.futures import ThreadPoolExecutor
from datetime import datetime

HOME = os.path.expanduser("~")
CACHE = os.path.join(HOME, ".cache", "ai-limits")
STATE = os.path.join(CACHE, "state.json")
WAIT = 75            # seconds for one program
CLAUDE_FRESH = 1800  # Claude takes about 20 s of processor time to start: its own saved numbers are used while they are younger than this
FORCE = "--now" in sys.argv
COPY = re.compile(r"(bak|backup|old|copy|restored)", re.I)  # a copied login must not be used, it could log out the real one
PLAIN = re.compile(r"[A-Za-z0-9._-]+")  # the name of a folder becomes part of a command, so nothing else is let in

# The program of every AI and the variable that gives it a folder of its own. Gemini has none, it gets another home directory
OWN = {"Claude": ("claude", "CLAUDE_CONFIG_DIR"), "Codex": ("codex", "CODEX_HOME"), "Gemini": ("agy", "HOME")}
SHORT = "# made by AI Limits"


# ---------- helpers ----------

def command(kind, folder, win):
    """What a person types to use the account in this folder"""
    exe, variable = OWN[kind]
    name = os.path.basename(folder)
    if name == "." + kind.lower():
        return exe
    if win:
        return '$env:%s="$HOME\\%s"; %s' % (variable, name, exe)
    return "%s=~/%s %s" % (variable, shlex.quote(name), exe)


def short(folder):
    """The short command for this folder, if accounts.py has made one"""
    name = os.path.basename(folder).lstrip(".")
    try:
        with open(HOME + "/.local/bin/" + name, encoding="utf-8", errors="replace") as f:
            text = f.read(500)
        return name if SHORT in text and folder in text else None
    except OSError:
        return None


def windows_homes():
    return [d for d in glob.glob("/mnt/c/Users/*") if os.path.isdir(d + "/AppData") and os.access(d, os.R_OK)
            and os.path.basename(d) not in ("Default", "All Users", "Default User", "Public")]


def folders(home):
    """The folders in a home where a CLI could keep a login."""
    try:
        with os.scandir(home) as it:
            return sorted(e.path for e in it if PLAIN.fullmatch(e.name) and not COPY.search(e.name) and is_dir(e))
    except OSError:
        return []


def is_dir(e):
    try:
        return e.is_dir()
    except OSError:
        return False


def program(name, win):
    if win:
        path = shutil.which(name + ".exe")
        if path:
            return path
        spots = {"claude": ["AppData/Local/Microsoft/WinGet/Packages/Anthropic.ClaudeCode*/claude.exe", ".local/bin/claude.exe"],
                 "codex": ["AppData/Local/Programs/OpenAI/Codex/bin/codex.exe"], "agy": ["AppData/Local/agy/bin/agy.exe"]}
        found = [f for p in spots.get(name, []) for f in glob.glob(win + "/" + p)]
        return found[0] if found else None
    spots = [HOME + "/.local/bin", HOME + "/bin", "/usr/local/bin", *sorted(glob.glob(HOME + "/.nvm/versions/node/*/bin"), reverse=True)]
    # The PATH of Windows is left out: a Windows program would answer for the wrong login
    spots += [p for p in os.environ.get("PATH", "").split(":") if not p.startswith("/mnt/")]
    return shutil.which(name, path=":".join(spots))


def surroundings(exe, win, **more):
    if win:
        env = dict(os.environ)
        env["WSLENV"] = ":".join([env.get("WSLENV", ""), *(k + "/p" for k in more)]).strip(":")
    else:
        env = {"HOME": HOME, "TERM": "dumb", "LANG": "C.UTF-8", "USER": os.environ.get("USER", ""),
               "PATH": os.path.dirname(exe) + ":/usr/local/bin:/usr/bin:/bin"}
    env.update(more)
    return env


def talk(cmd, env, cwd, first, answer):
    """Starts a program that speaks JSON line by line; answer(message, send) returns the result or None to go on."""
    p = subprocess.Popen(cmd, stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL,
                         text=True, encoding="utf-8", errors="replace", env=env, cwd=cwd)
    timer = threading.Timer(WAIT, p.kill)
    timer.start()

    def send(o):
        p.stdin.write(json.dumps(o) + "\n")
        p.stdin.flush()
    try:
        send(first)
        for line in p.stdout:
            try:
                m = json.loads(line)
            except ValueError:
                continue
            r = answer(m, send) if isinstance(m, dict) else None
            if r is not None:
                return r
    finally:
        timer.cancel()
        p.kill()
        p.wait()
    raise RuntimeError("no answer")


def stamp(s):
    return int(datetime.fromisoformat(s.replace("Z", "+00:00")).timestamp()) if s else None


def window(minutes, used, resets, label=None):
    return {"minutes": minutes, "used": round(float(used), 1), "resets": resets, "label": label}


# ---------- Claude ----------

def claude_file(home, d):
    own = d + "/.claude.json"
    return home + "/.claude.json" if os.path.basename(d) == ".claude" and not os.path.exists(own) else own


def find_claude(home, win):
    for d in folders(home):
        if os.path.exists(d + "/.credentials.json") and os.path.exists(claude_file(home, d)):
            try:
                with open(claude_file(home, d), encoding="utf-8") as f:
                    who = json.load(f).get("oauthAccount") or {}
            except (OSError, ValueError):
                continue
            if who.get("accountUuid"):
                yield {"dir": d, "id": who["accountUuid"], "email": who.get("emailAddress"), "plan": who.get("planDisplayName")}


def claude_windows(u):
    out = []
    for x in u.get("limits") or []:
        kind, used = x.get("kind"), x.get("percent_precise", x.get("percent"))
        if used is None:
            continue
        if kind == "weekly_scoped":
            name = ((x.get("scope") or {}).get("model") or {}).get("display_name")
            if used > 0:
                out.append(window(10080, used, stamp(x.get("resets_at")), name))
        else:
            out.append(window(10080 if x.get("group") == "weekly" else 300, used, stamp(x.get("resets_at"))))
    if not out:
        for key, minutes in (("five_hour", 300), ("seven_day", 10080)):
            x = u.get(key)
            if x and x.get("utilization") is not None:
                out.append(window(minutes, x.get("utilization_precise") or x["utilization"], stamp(x.get("resets_at"))))
    return out


def ask_claude(login, home, win):
    result = {k: login[k] for k in ("id", "email", "plan")}
    with open(claude_file(home, login["dir"]), encoding="utf-8") as f:
        saved = json.load(f).get("cachedUsageUtilization") or {}
    if saved.get("accountUuid") == login["id"] and saved.get("utilization"):
        result.update(asof=int(saved["fetchedAtMs"] / 1000), windows=claude_windows(saved["utilization"]))
        if time.time() - result["asof"] < (60 if FORCE else CLAUDE_FRESH) and result["windows"]:
            return result
    exe = program("claude", win)
    if not exe:
        raise RuntimeError("program not found")
    more = {} if os.path.basename(login["dir"]) == ".claude" else {"CLAUDE_CONFIG_DIR": login["dir"]}

    def answer(m, send):
        if m.get("type") == "control_response":
            return m["response"].get("response") or {}
    try:
        r = talk([exe, "--safe-mode", "--no-session-persistence", "-p", "--verbose", "--input-format", "stream-json",
                  "--output-format", "stream-json"], surroundings(exe, win, **more), home if win else CACHE,
                 {"type": "control_request", "request_id": "1", "request": {"subtype": "get_usage"}}, answer)
        w = claude_windows(r.get("rate_limits") or {})
        if not w:
            raise RuntimeError("limits not available")
        result.update(asof=int(time.time()), windows=w)
    except Exception as e:
        if not result.get("windows"):
            raise
        result["error"] = str(e)
    return result


# ---------- Codex ----------

def find_codex(home, win):
    for d in folders(home):
        if os.path.exists(d + "/auth.json") and os.path.exists(d + "/installation_id"):
            yield {"dir": d}
        elif os.path.basename(d) == ".codex" and os.path.exists(d + "/auth.json"):
            yield {"dir": d}


def ask_codex(login, home, win):
    exe = program("codex", win)
    if not exe:
        raise RuntimeError("program not found")
    more = {} if os.path.basename(login["dir"]) == ".codex" else {"CODEX_HOME": login["dir"]}
    got = {}

    def answer(m, send):
        if m.get("id") == 1:
            send({"method": "initialized"})
            send({"id": 2, "method": "account/read", "params": {}})
            send({"id": 3, "method": "account/rateLimits/read"})
        elif m.get("id") in (2, 3):
            if "error" in m:
                raise RuntimeError(m["error"].get("message", "error")[:120])
            got[m["id"]] = m["result"]
            if len(got) == 2:
                return got
    talk([exe, "app-server"], surroundings(exe, win, **more), home if win else CACHE,
         {"id": 1, "method": "initialize", "params": {"clientInfo": {"name": "usage-widget", "version": "1"}}}, answer)
    who, limits = got[2].get("account") or {}, got[3]
    windows = []
    groups = limits.get("rateLimitsByLimitId") or {"codex": limits.get("rateLimits") or {}}
    for key, g in sorted(groups.items(), key=lambda x: x[0] != "codex"):
        for part in ("primary", "secondary"):
            x = g.get(part)
            if x and (key == "codex" or x["usedPercent"] > 0):
                windows.append(window(x.get("windowDurationMins"), x["usedPercent"], x.get("resetsAt"),
                                      None if key == "codex" else g.get("limitName") or key))
    plan = who.get("planType") or ""
    return {"id": limits.get("accountId") or who.get("email"), "email": who.get("email"), "asof": int(time.time()),
            "plan": {"prolite": "Pro Lite"}.get(plan, plan.replace("_", " ").title()), "windows": windows}


# ---------- Gemini (the program agy) ----------

def find_gemini(home, win):
    if win:
        if os.path.isdir(home + "/.gemini/antigravity-cli"):
            yield {"dir": home + "/.gemini", "quiet": True}  # Windows keeps this login elsewhere: say nothing when there is none
        return
    if glob.glob(home + "/.gemini/antigravity-cli/antigravity-oauth-token*"):
        yield {"dir": home + "/.gemini"}
    for d in folders(home):   # a folder that serves as the home directory of one more login
        if os.path.basename(d).startswith(".gemini-") and glob.glob(d + "/.gemini/antigravity-cli/antigravity-oauth-token*"):
            yield {"dir": d}


def ask_gemini(login, home, win):
    exe = program("agy", win)
    if not exe:
        raise RuntimeError("program not found")
    more = {} if os.path.basename(login["dir"]) == ".gemini" else {"HOME": login["dir"]}
    log = (home + "/AppData/Local/Temp" if win else CACHE) + "/ai-limits-agy%s.log" % os.path.basename(login["dir"]).replace(".gemini", "")
    if os.path.exists(log):
        os.remove(log)
    shown = log.replace("/mnt/c/", "C:\\").replace("/", "\\") if win else log
    r = subprocess.run([exe, "--log-file", shown, "usage", "--json"], stdin=subprocess.DEVNULL, capture_output=True,
                       timeout=WAIT, env=surroundings(exe, win, **more), cwd=home if win else CACHE)
    try:
        groups = json.loads(r.stdout.decode("utf-8", "replace"))["command"]["data"]["groups"]
    except (ValueError, KeyError, TypeError):
        raise RuntimeError("no answer")
    windows = []
    for i, g in enumerate(groups):
        for b in g["buckets"]:
            used = (1 - b.get("remaining_fraction", 0)) * 100
            if i == 0 or used > 0.05:
                windows.append(window({"weekly": 10080, "5h": 300}.get(b.get("window")), used, stamp(b.get("reset_time")),
                                      None if i == 0 else g["name"].replace(" models", "")))
    email = None
    if os.path.exists(log):
        with open(log, encoding="utf-8", errors="replace") as f:
            email = (re.findall(r"email=([^,\s]+@[^,\s]+)", f.read()) or [None])[-1]
    return {"id": email or login["dir"], "email": email, "plan": None, "asof": int(time.time()), "windows": windows}


KINDS = [("Claude", find_claude, ask_claude), ("Codex", find_codex, ask_codex), ("Gemini", find_gemini, ask_gemini)]


# ---------- all together ----------

def main():
    os.makedirs(CACHE, exist_ok=True)
    try:
        with open(STATE, encoding="utf-8") as f:
            old = json.load(f)
    except (OSError, ValueError):
        old = {}

    jobs, known = [], {}
    for home, win in [(HOME, None)] + [(h, h) for h in windows_homes()]:
        for kind, find, ask in KINDS:
            for login in find(home, win):
                place = "Windows" if win else "WSL"
                # Claude tells the account beforehand, so the same one is not asked twice
                same = known.get((kind, login.get("id"))) if login.get("id") else None
                if same:
                    same["where"].add(place)
                    continue
                job = {"kind": kind, "ask": ask, "login": login, "home": home, "win": win, "where": {place}}
                jobs.append(job)
                if login.get("id"):
                    known[(kind, login["id"])] = job

    def run(job):
        key, login = job["kind"] + " " + job["login"]["dir"], job["login"]
        try:
            r = job["ask"](login, job["home"], job["win"])
        except Exception as e:
            r = dict(old.get(key) or {})
            if r and login.get("id") and r.get("id") != login["id"]:
                r = {}
            if not r and login.get("quiet"):
                return None
            r.setdefault("id", login.get("id") or login["dir"])
            r.setdefault("email", login.get("email"))
            r.setdefault("windows", [])
            r["error"] = "no answer in time" if isinstance(e, subprocess.TimeoutExpired) else str(e)
        r.update(service=job["kind"], dir=os.path.basename(login["dir"]), key=key, where=job["where"], place="Windows" if job["win"] else "WSL",
                 command=command(job["kind"], login["dir"], job["win"]), short=None if job["win"] else short(login["dir"]))
        return r

    with ThreadPoolExecutor(2) as pool:
        results = [r for r in pool.map(run, jobs) if r]

    accounts = {}
    for r in results:
        a = accounts.setdefault((r["service"], r["id"]), r)
        if a is not r:
            a["where"] |= r["where"]
            if r.get("asof", 0) > a.get("asof", 0) + 60:
                a.update(windows=r["windows"], asof=r["asof"])
                a.pop("error", None)
    state = {r["key"]: {k: v for k, v in r.items() if k not in ("where", "error", "key", "command", "short")} for r in results if r["windows"]}
    with open(STATE + ".new", "w", encoding="utf-8") as f:
        json.dump(state, f, ensure_ascii=False)
    os.replace(STATE + ".new", STATE)

    out = [{**{k: v for k, v in a.items() if k != "key"}, "where": sorted(a["where"], reverse=True)} for a in accounts.values()]
    order = [k[0] for k in KINDS]
    out.sort(key=lambda a: order.index(a["service"]))
    sys.stdout.reconfigure(encoding="utf-8")
    print(json.dumps({"at": int(time.time()), "accounts": out}, ensure_ascii=False))


if __name__ == "__main__":
    main()
