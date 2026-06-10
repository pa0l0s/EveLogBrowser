# EVE Log Browser

Real-time combat overlay for EVE Online. Reads the game's combat log files live and displays damage, enemy pilots, drone activity, logistics received, and alerts — all in a compact, dark-themed, always-on-top window designed to sit alongside the game client.

## Download

**[⬇️ EveLogBrowser.exe (latest release)](https://github.com/pa0l0s/EveLogBrowser/releases/latest)**

Requires [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) (Windows x64).

---

## Features

- **DPS Chart** — real-time bar chart of incoming and outgoing damage with a 30-second rolling average line; scrollable 60-minute history
- **Pilots Tab** — every enemy pilot who has attacked you (weapons, drones, EWAR) with per-pilot damage totals and a zKillboard shortcut
- **Drones Tab** — per-drone-type hit tracking: total damage and hit count
- **Logi Tab** — remote shield, armor, and capacitor received per pilot with running totals
- **Log Tab** — raw combat log stream with keyword filtering and color-coded lines
- **Alerts Tab** — configurable notifications for EWAR and enemy pilot events
- **Always-on-top**, semi-transparent window that stays visible over the game
- **Multi-character** — detects all active game sessions automatically
- **Single-file EXE** — no installer, no configuration, just run it

---

## Screenshots

### Combat Chart
Incoming (red) and outgoing (white) damage bars per time period, with smooth rolling-average lines. Mouse-wheel to scroll back through up to 60 minutes of history.

![Combat Chart](https://img.lightshot.app/79ZbQfM6QIC4VhsyspOp9w.png)

---

### Pilots Tab
Every attacker listed with total damage dealt. Persists until the Reset button is clicked or the app is restarted. Right-click or use the zKillboard button to look up any pilot.

![Pilots Tab](https://img.lightshot.app/PgromcHCSMKWxHNHA79EFA.png)

---

### Drones Tab
Tracks hostile drones separately — shows weapon/drone name, total hits, and total damage for each drone type used against you.

![Drones Tab](https://img.lightshot.app/GSbiaenxQBGLUiBn2jivnw.png)

---

### Logi Tab
Remote logistics received — shield (blue), armor (orange), and capacitor (gold) repaired per pilot, with column and grand totals at the bottom.

![Logi Tab](https://img.lightshot.app/5kNl6uuKSke0ImAcnKCxvA.png)

---

### Log Tab
Raw combat log lines with real-time filtering. Type any keyword in the filter box to narrow the stream. Lines are color-coded by type (damage taken, damage dealt, EWAR, logi).

![Log Tab](https://img.lightshot.app/Rj_412nbSUq7ooimXe6Y4Q.png)

---

### Alerts Tab
Configurable alerts for incoming EWAR (warp disruption, webifier, neut, etc.) and new enemy pilot detections. Visual and optional sound notifications.

![Alerts Tab](https://img.lightshot.app/Z1O8V3jBTdKLh5xjXha8XQ.png)

---

### Options
Set log directory, window transparency, chart period, chart window width, and auto-reset behaviour on new login.

![Options](https://img.lightshot.app/2rz0SN98Ss2kTgxwUt5loA.png)

---

## Installation

1. Install [.NET 10 Desktop Runtime (x64)](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
2. Download **EveLogBrowser.exe** from the [Releases page](https://github.com/pa0l0s/EveLogBrowser/releases/latest)
3. Place it anywhere (e.g. your EVE tools folder)
4. Run it — no installer, no configuration required

The app auto-detects your EVE log directory (`Documents\EVE\logs\Gamelogs`) and starts reading the current session immediately.

---

## Usage

- **Start EVE Online** before (or after) launching the overlay — it auto-picks up the log file within a few seconds
- **Reset button** (top bar) — clears all combat data for the current session
- **Mouse-wheel on chart** — scroll back through combat history
- **Log tab filter** — type a pilot name or keyword to filter the raw log stream
- The window is **always-on-top** and **semi-transparent** — use the Opacity slider in Options to adjust

### Log file location

EVE writes combat logs to:
```
%USERPROFILE%\Documents\EVE\logs\Gamelogs\
```
The app watches this folder for new files and updates live.

---

## Build from Source

Requirements: .NET 10 SDK, Windows

```powershell
git clone https://github.com/pa0l0s/EveLogBrowser.git
cd EveLogBrowser

# Run in development
dotnet run --project src/EveLogBrowser

# Build single-file release EXE (framework-dependent)
dotnet publish src/EveLogBrowser/EveLogBrowser.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish/
```

Output: `publish/EveLogBrowser.exe` (~400 KB). Requires .NET 10 Desktop Runtime on the target machine.

---

## Supported Log Line Formats

| Type | Example |
|------|---------|
| Damage taken (corp pilot) | `245 from Eddik[TRX26](Hyperion) - Neutron Blaster Cannon II - Penetrates` |
| Damage taken (no corp) | `87 from Janet Hopkins - Hornet I - Smashes` |
| Damage dealt | `310 to Guristas Scout - Light Electron Blaster II - Hits` |
| EWAR on you | `Warp Disruption attempt from Griffon [EWAR] - to you!` |
| Remote shield | `450 remote shield boosted by Basilisk [LOGI] [PilotName] - - Large Remote Shield Booster II` |
| Remote armor | `380 remote armor repaired by Oneiros [LOGI] [PilotName] - - Large Remote Armor Repairer II` |
| Remote cap | `200 energy transferred by Guardian [LOGI] [PilotName] - - Large Capacitor Transmitter II` |

---

## License

MIT
