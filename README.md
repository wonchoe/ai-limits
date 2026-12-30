# AI Limits

A small Windows widget that shows how much of your Claude, Codex and Gemini limits is used and when they reset, for all your accounts at once.

<p align="center"><img src="docs/cards.png" width="558" alt="The widget with six accounts: used share of the limit and time until the reset"></p>

Collapsed, it is a strip that fits along the edge of the screen:

<p align="center"><img src="docs/strip.png" width="702" alt="The same six accounts as a thin strip"></p>

## What it does

- **Finds accounts by itself.** Every login of a supported CLI in WSL and Windows appears without any setup. Log in to a second account in its own folder and it gets its own card.
- **Shows an account once**, even if you are logged in to it in both WSL and Windows.
- **Puts the limit that matters first.** Each card shows the fullest limit of the account. Point at a card to see the others, the exact reset time and how much of the period has passed.
- **Speaks English and Ukrainian.** It starts in the language of Windows, and you can switch in the settings.
- **Never opens your credential files.** It checks that they exist and asks the official CLIs for the numbers.

## Install

You need Windows 10 or 11, WSL with Python 3.10 or newer, and at least one of the CLIs below, logged in. The widget is built with the C# compiler that is already part of Windows, so there is nothing else to download.

Run in WSL:

```bash
gh repo clone wonchoe/ai-limits
cd ai-limits
./install.sh
```

This puts the widget into `%LOCALAPPDATA%\AiLimits` and starts it. Run it again after an update.

To remove it, turn off "Start with Windows", quit the widget and delete that folder.

## Use

| To | Do this |
|---|---|
| Move it | Drag it anywhere. It remembers its place |
| Make it a strip | Press **Collapse**. Click the strip to expand it |
| Get fresh numbers | Press **Refresh** |
| Start it with Windows, change the language, keep it on top | Press the settings button, or right-click the widget |
| Hide or show it | Click its icon near the clock |

## Supported CLIs

| AI | Where the numbers come from | Where logins are looked for |
|---|---|---|
| Claude | `claude`, usage request | `~/.claude` and any other folder in the home directory with a Claude login |
| Codex | `codex app-server` | `~/.codex` and any other folder in the home directory with a Codex login |
| Gemini | `agy usage` | One login in WSL and one in Windows |

To add another Claude or Codex account, log in with a folder of its own:

```bash
CLAUDE_CONFIG_DIR=~/.claude-work claude
mkdir -p ~/.codex-work && CODEX_HOME=~/.codex-work codex login
```

Folders with `backup`, `bak`, `old`, `copy` or `restored` in their name are skipped, because using a copied login can log out the original.

## Good to know

- Numbers refresh every 5 minutes. Claude's can be up to 30 minutes old, because asking its CLI takes noticeable processor time. **Refresh** asks right away.
- The widget does not start WSL by itself. While WSL is off it shows the last numbers, and it catches up soon after WSL starts.
- Only the default WSL distribution is searched.
- The CLIs can change how they report limits. If a card says "No data", update the CLI and check that you are still logged in.

## How it is built

| File | What it is |
|---|---|
| [`limits.py`](limits.py) | Finds the logins, asks the CLIs and prints JSON. Works on its own: `python3 limits.py` |
| [`widget/Widget.cs`](widget/Widget.cs) | The window, in WPF, one file |
| [`install.sh`](install.sh) | Builds, installs and starts it |
| [`docs/pictures.sh`](docs/pictures.sh) | Draws the pictures above with invented accounts |

To support another CLI, add a `find_…` and an `ask_…` function to `limits.py` and list them in `KINDS`. The widget shows it without changes; a logo and a color go into `Looks` in `Widget.cs`.

<details>
<summary>The widget in Ukrainian</summary>
<p align="center"><img src="docs/cards-uk.png" width="558" alt="The same widget in Ukrainian"></p>
</details>

---

This is an unofficial tool. Claude, Codex, Gemini and their logos belong to Anthropic, OpenAI and Google.
