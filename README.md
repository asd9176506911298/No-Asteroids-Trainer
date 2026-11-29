# No Asteroids Trainer

A small, memory-only trainer for the Steam game **No Asteroids**. One Windows `.exe`, nothing to install, and **it never modifies the game files**.

> **This trainer is free and open source (GPL-3.0).** It has no activation codes, accounts, ads or paid tiers. **If you paid for it, you were scammed — ask for a refund.** The only official place to get it is this repository: <https://github.com/asd9176506911298/No-Asteroids-Trainer>. Compare the SHA-256 printed by the build / listed in the release before you run any copy.

> **Made with AI.** This project was written by [Claude](https://claude.ai) (Anthropic's AI assistant), working with [@asd9176506911298](https://github.com/asd9176506911298), who tested it against the real game. Please read the code before you run it. That is why it is open source.

## Please play fair

This is meant for **single-player** fun: skipping grind, trying builds, recovering from a mistake.

- It is **not blocked** in online co-op, but please **don't use it in ways that spoil other people's games**.
- No Asteroids has **leaderboards, even in single-player**. Please don't use the trainer to rush to the end or post impossible times and scores. Finishing absurdly fast makes the board meaningless for everyone else.
- Use it at your own risk. This project is unofficial and not affiliated with the game's developer.

## Features

- Infinite oxygen, infinite throwables
- Global game speed (experimental)
- Set money, add ore
- Set the day and the ship clock
- Get any tool (one by one, or all of them)
- Edit tool stats live (power / rate / radius / reach), restore one tool or all tools to the original values
- One-click max for skills, tool upgrades, charges & gear, turret upgrades
- Button to open the game's DevTools
- Hotkeys: **none by default**. Click "Set hotkey" next to a switch and press the combination you want (Esc cancels; click `×` or right-click the button to clear it)
- 29 languages. Item and ore names come straight from the game's own translations; the trainer's own labels are translated for English, 繁體中文, 简体中文, 日本語, 한국어, Español, Português (BR), Français, Deutsch and Русский (other languages show English labels)
- It remembers your language and hotkeys in `%APPDATA%\NaTrainer\settings.ini`. Nothing else is saved.

## Use

1. Download `NaTrainer.exe` from [Releases](../../releases), or build it yourself (below).
2. **Recommended order:** start the game from Steam, load your save and get into the game, **then** run `NaTrainer.exe`. This connects fastest.
3. Running the trainer first also works: it says *Waiting for the game…* and connects by itself. It will show *Connected to the game, waiting for it to finish loading* until you have loaded a save. On a slow PC or a virtual machine this can take 30 seconds or more.
4. When the dot turns green, use the switches and buttons. If you close and restart the game, the trainer reconnects by itself.

Requires Windows 10/11 (.NET Framework 4.x, already built in). Run it as the same Windows user as the game.

## Build

```
build.bat
```

It uses the C# compiler that ships with Windows (`%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`), writes `dist\NaTrainer.exe` and prints its SHA-256. The GitHub Actions workflow does the same on every push, so you can compare hashes.

## How it works

1. `Native.cs` finds the game's main process (`No Asteroids.exe` without `--type=`) and asks it to open Node's inspector on `127.0.0.1:9229`, the same thing `process._debugProcess(pid)` does. No command-line flag is used and nothing is written to disk.
2. `Cdp.cs` talks to that inspector over a WebSocket.
3. `src/agent.js` is evaluated inside the game's main process, in memory only. It attaches Electron's `webContents.debugger` to the game window and looks through the closure scopes of the page's event listeners for the object that owns `state.credits` (a number) and `changed()` (a function). That is the game object, whatever its minified name is. The tool table is found the same way, by its shape (an array whose first item is `pickaxe`).
4. Each button runs a small function on that object (see `OPS` and `TOPS` in `agent.js`). Toggles use a 50 ms timer inside the page.
5. When the trainer closes it clears the timers, restores game speed, detaches the debugger and closes the inspector.

While connected, the inspector listens on localhost without authentication, like any `--inspect` session.

## Limits

- Tested on the game version current at the time of writing. If the game renames `state.credits` or `changed()`, you will see an error in the box at the bottom.
- Tool stats and some upgrades may only be read by the game at the start of a run.
- Windows only for now.

## Tests

`tests/run.sh` (Linux, Node + Playwright + Mono) runs the C# core against a fake game process (a real Node inspector plus a real Chromium page).

## License

GPL-3.0-or-later. See [LICENSE](LICENSE). You may use, modify and share it (even for a fee), but anyone who distributes a copy or a modified version must give the recipients the full source code under the same license. Selling it as a closed-source program is not allowed.
