# Fallout Terminal

A console recreation of the **Fallout 4** terminal hacking minigame, styled after
the ROBCO Industries Termlink. Built to run on a Raspberry Pi driving a real
green-phosphor CRT monitor, but it runs on any terminal (Windows, Linux, macOS).

It's a pure console app — ANSI colours and cursor positioning, no GUI — so it
looks right on a bare TTY.

<img width="400" height="225" alt="FalloutTerminal" src="https://github.com/user-attachments/assets/bc8c9b4f-a86b-447a-836a-e0c4364ef1ab" />


## The hacking minigame

You're shown a two-column memory dump full of junk characters with password
words hidden inside. Find the correct password before you run out of attempts.

- **4 attempts.** A wrong guess reports its *likeness* — how many letters are in
  the correct position — to help you narrow it down.
- **Bracket tricks:** matching pairs on the same line like `<...>`, `(...)`,
  `[...]`, `{...}` can be selected to either **remove a dud** word or, more
  rarely, **replenish your attempts** back to 4.
- Guess right → **ACCESS GRANTED**. Run out of attempts → **LOCKOUT**.

### Controls

| Key | Action |
|-----|--------|
| Arrow keys / WASD | Move the cursor between tokens |
| Enter / Space | Select the highlighted word or bracket |
| Esc | Quit the current round |
| 1–4 | Pick difficulty from the menu |
| Q | Log out |

### Difficulty

Difficulty controls the password length and how many candidates appear:

| Level | Word length |
|-------|-------------|
| Novice | 4–5 letters |
| Advanced | 6–8 letters |
| Expert | 8–10 letters |
| Master | 11–12 letters |

## How to install on Raspberry Pi

First install .NET if not already installed:
```bash
curl -sSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 10.0
```

Then download and run the repo:
```bash
git clone https://github.com/nullsoftware/FalloutTerminal.git
cd FalloutTerminal/FalloutTerminal
dotnet run
```

> Requires a 64-bit Raspberry Pi OS (`uname -m` reports `aarch64`), since the
> .NET 10 SDK is ARM64-only. For the full CRT effect, run it from the console/TTY
> rather than a desktop terminal window.

## Building from source

Requires the **.NET 10 SDK**.

```bash
dotnet build      # compile
dotnet run        # build and run
```

## Project layout

| File | Purpose |
|------|---------|
| `Program.cs` | Boot sequence and difficulty menu |
| `HackingGame.cs` | The minigame: board generation, navigation, rules |
| `WordBank.cs` | Password word lists per difficulty |
| `TerminalUI.cs` | Colours, typewriter output, beeps |


Copyright (c) Null Software, 2026.
