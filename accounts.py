#!/usr/bin/env python3
"""What the widget starts in a terminal of WSL: one more account, a terminal for an account, a short command.

  accounts.py add   <Claude|Codex|Gemini> <name> [uk]   makes a folder for the account and lets the CLI itself do the login
  accounts.py open  <Claude|Codex|Gemini> <folder>      a terminal with this account
  accounts.py short <Claude|Codex|Gemini> <folder>      a command like codex-work in ~/.local/bin
"""
import json, os, re, shlex, shutil, subprocess, sys
import limits
from limits import HOME, KINDS, OWN

MARK = ".ai-limits"           # lies in a folder that was made here: only such a folder may be used again or removed
NAME = re.compile(r"[a-z0-9][a-z0-9-]{0,19}")
LOGIN = {"Claude": ["auth", "login"], "Codex": ["login"], "Gemini": ["login"]}
UK = "uk" in sys.argv[4:]


def say(english, ukrainian):
    print(ukrainian if UK else english, flush=True)


def finder(kind):
    return next(k for k in KINDS if k[0] == kind)


def login_in(kind, folder):
    return next((l for l in finder(kind)[1](HOME, None) if l["dir"] == folder), None)


def add(kind, name):
    if not NAME.fullmatch(name) or limits.COPY.search(name):
        say("This name cannot be used.", "Така назва не підходить.")
        return False
    folder = "%s/.%s-%s" % (HOME, kind.lower(), name)
    program, variable = OWN[kind]
    exe = limits.program(program, None)
    if not exe:
        say("The program %s is not installed in WSL. Install it first, then try again." % program,
            "Програми %s немає у WSL. Спершу встановіть її, потім спробуйте ще раз." % program)
        return False
    if os.path.lexists(folder) and (login_in(kind, folder) or not os.path.exists(folder + "/" + MARK)):
        say("The folder %s is already there. Choose another name." % folder, "Папка %s вже є. Виберіть іншу назву." % folder)
        return False
    os.makedirs(folder, mode=0o700, exist_ok=True)
    open(folder + "/" + MARK, "w").close()
    if kind == "Gemini":      # this folder becomes the home of the program: git and SSH should still work in it
        for f in (".gitconfig", ".ssh"):
            if os.path.exists(HOME + "/" + f) and not os.path.lexists(folder + "/" + f):
                os.symlink(HOME + "/" + f, folder + "/" + f)

    say("New %s account: %s\n\nA page for the login opens in the browser. If it does not, open the address shown below.\n"
        "Check that you choose the NEW account there: the browser may still be logged in to another one.\n" % (kind, name),
        "Новий акаунт %s: %s\n\nУ браузері відкриється сторінка входу. Якщо ні, відкрийте адресу, яка з'явиться нижче.\n"
        "Перевірте, що обираєте там НОВИЙ акаунт: браузер може ще пам'ятати інший.\n" % (kind, name))
    env = dict(os.environ, PATH=os.path.dirname(exe) + ":" + os.environ.get("PATH", ""), **{variable: folder})
    try:
        code = subprocess.run([exe, *LOGIN[kind]], env=env, cwd=folder).returncode
    except KeyboardInterrupt:
        code = 1
    login = login_in(kind, folder)
    if not login:
        shutil.rmtree(folder)
        say("\nThe login was not finished (code %s). Nothing was added." % code, "\nВхід не завершено (код %s). Нічого не додано." % code)
        return False

    same = twin(kind, login)
    if same:
        shutil.rmtree(folder)
        say("\nThis is the account you already have (%s). Nothing was added.\nLog out of it in the browser or use a private window, then try again." % same,
            "\nЦе акаунт, який у вас уже є (%s). Нічого не додано.\nВийдіть з нього у браузері або візьміть приватне вікно і спробуйте ще раз." % same)
        return False
    command = short(kind, folder)
    say("\nDone. The account appears in the widget in a moment.", "\nГотово. Акаунт з'явиться у віджеті за мить.")
    say("To use it, type: " + (command or limits.command(kind, folder, None)), "Щоб ним користуватися, наберіть: " + (command or limits.command(kind, folder, None)))
    return True


def twin(kind, login):
    """The folder in which the same account is logged in already"""
    _, find, ask = finder(kind)
    try:
        mine = login.get("id") or ask(login, HOME, None)["id"]
    except Exception:
        return None           # cannot be told now; the widget shows the same account once anyway
    for other in find(HOME, None):
        if other["dir"] != login["dir"] and other.get("id") == mine:
            return os.path.basename(other["dir"])
    try:
        with open(limits.STATE, encoding="utf-8") as f:
            known = json.load(f).values()
    except (OSError, ValueError):
        known = []
    for k in known:
        # In Windows the same account is no hindrance: here it is new
        if k.get("service") == kind and k.get("id") == mine and k.get("place") == "WSL" and k.get("dir") != os.path.basename(login["dir"]):
            return k["dir"]
    return None


def short(kind, folder):
    """Makes the short command and returns its name, or None when something else has that name"""
    name = os.path.basename(folder).lstrip(".")
    file = HOME + "/.local/bin/" + name
    if limits.short(folder):
        return name
    if os.path.lexists(file) or shutil.which(name):
        return None
    program, variable = OWN[kind]
    os.makedirs(os.path.dirname(file), exist_ok=True)
    with open(file, "w") as f:
        f.write('#!/bin/sh\n%s\n%s=%s exec %s "$@"\n' % (limits.SHORT, variable, shlex.quote(folder), program))
    os.chmod(file, 0o755)
    return name


def terminal(kind, folder):
    shell = os.environ.get("SHELL") or "/bin/bash"
    os.chdir(HOME)
    os.execvp(shell, [shell, "-ic", limits.command(kind, folder, None) + "; exec " + shlex.quote(shell)])


def main():
    what, kind, name = sys.argv[1:4]
    if what == "add":
        done = False
        try:
            done = add(kind, name)
        finally:
            if done:          # the widget looks for this file
                open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "changed"), "w").close()
            if sys.stdin.isatty():
                say("\nPress Enter to close this window.", "\nНатисніть Enter, щоб закрити вікно.")
                sys.stdin.readline()
        sys.exit(0 if done else 1)
    folder = HOME + "/" + os.path.basename(name)
    if not login_in(kind, folder):
        sys.exit("no login in " + folder)
    if what == "open":
        terminal(kind, folder)
    elif what == "short":
        print(short(kind, folder) or "")


if __name__ == "__main__":
    main()
