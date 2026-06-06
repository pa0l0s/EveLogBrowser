# EVE Online Combat & Navigation Tracker — Design Spec
**Date:** 2026-06-06  
**Status:** Approved

---

## Overview

A Windows Desktop Application (WPF / .NET 8) that parses EVE Online game logs in real-time to provide combat DPS tracking, navigation intel, pilot threat assessment, and system notifications. All data is in-memory per session — no database.

---

## Tech Stack

| Concern | Choice |
|---|---|
| Framework | WPF / .NET 8 |
| MVVM | CommunityToolkit.Mvvm |
| Charts | LiveCharts2 (WPF) |
| Log I/O | FileSystemWatcher + StreamReader |
| Threading | Background threads + Dispatcher.InvokeAsync |

---

## Project Structure

```
EveLogBrowser/
├── Models/
│   ├── DamageEvent.cs
│   ├── CombatSession.cs
│   ├── AttackerRecord.cs
│   ├── SystemChangeEvent.cs
│   ├── NotificationEvent.cs
│   └── LoginEvent.cs
├── Parsing/
│   ├── LogWatcher.cs          — FileSystemWatcher wrapper, one per client
│   ├── LogParser.cs           — pure static: string line → typed event
│   └── SessionDetector.cs     — detects new Listener: / Session Started: blocks
├── Services/
│   ├── CombatTracker.cs       — accumulates events, calculates DPS, manages resets
│   ├── ClientManager.cs       — discovers log files, manages LogWatcher instances
│   └── NotificationService.cs — filters alert-worthy log events
├── ViewModels/
│   ├── MainViewModel.cs
│   ├── TopStripViewModel.cs
│   ├── CombatViewModel.cs
│   ├── PilotsViewModel.cs
│   ├── LogViewModel.cs
│   ├── AlertsViewModel.cs
│   └── SettingsViewModel.cs
└── Views/
    ├── MainWindow.xaml
    ├── TopStripView.xaml
    ├── CombatView.xaml
    ├── PilotsView.xaml
    ├── LogView.xaml
    ├── AlertsView.xaml
    └── SettingsPanel.xaml
```

---

## Core Data Models

```csharp
record DamageEvent(
    DateTime Timestamp,
    DamageDirection Direction,   // Dealt | Taken
    int Amount,
    DamageType Type,             // EM | Thermal | Kinetic | Explosive | Unknown
    string ActorName,
    string WeaponName            // Dealt only; empty string for Taken
);

enum DamageType    { EM, Thermal, Kinetic, Explosive, Unknown }
enum DamageDirection { Dealt, Taken }

record AttackerRecord(
    string Name,
    int TotalDamage,
    Dictionary<DamageType, int> ByType
);

record SystemChangeEvent(DateTime Timestamp, string SystemName);
record NotificationEvent(DateTime Timestamp, string Message);
record LoginEvent(DateTime Timestamp, string CharacterName);
```

**`CombatSession`** holds the live state for one character:
- `List<DamageEvent> Events`
- `Dictionary<string, AttackerRecord> Attackers`
- `string CurrentSystem`
- `DateTime SessionStart`

---

## Log Parsing Pipeline

### File Discovery
`ClientManager` scans `%USERPROFILE%\Documents\EVE\logs\Gamelogs\` on startup for `.txt` files modified within the last 24 hours. Each file's header is read to extract the character name — one `LogWatcher` instance is created per unique character.

### Log File Header
```
------------------------------------------------------------
  Gamelog
  Listener: CharacterName
  Session Started: 2024.01.15 18:00:00
------------------------------------------------------------
```
`SessionDetector` watches for this block. A new `Listener:` entry appearing mid-file indicates a new login → triggers auto-reset if the setting is enabled.

### Line Format (after HTML tag stripping)
```
[ 2024.01.15 18:22:31 ] (combat) Your Heavy Missile Launcher II hits Pirate Frigate for 450 (Kinetic) damage.
[ 2024.01.15 18:22:33 ] (combat) Pirate Cruiser hits you for 120 (Thermal) damage.
[ 2024.01.15 18:22:40 ] (notify) Warp drive active...
```

### Parser Patterns

| Event | Captures |
|---|---|
| Damage dealt | timestamp, weapon name, target name, amount, damage type |
| Damage taken | timestamp, attacker name, amount, damage type |
| System change | timestamp, system name |
| Login/session | character name, session start time |
| Notification | timestamp, raw message text |

**Damage type** is extracted from the `(EM / Thermal / Kinetic / Explosive)` token. If absent, recorded as `Unknown` (rendered white/neutral on chart).

**Encoding:** `StreamReader` with `Encoding.Unicode` (UTF-16 LE), fallback to UTF-8 if no BOM. Opened with `FileShare.ReadWrite`.

**Bulk reads:** Up to 100 lines batched per `Changed` event → single bulk update dispatched to `CombatTracker`. Prevents UI thrashing during fleet fights.

---

## Combat Tracking

**Rolling DPS (10s window):** Sum of `Events` where `Timestamp >= now - 10s`, divided by 10. Recalculated on a 1-second `DispatcherTimer` tick.

**Totals per damage type:** LINQ sum over `Events`, filtered by `Direction` + `Type`.

**Session reset:** Clears `CombatSession`, raises `SessionReset` event. All ViewModels subscribe and refresh.

**Reset triggers:**
1. New `Listener:` entry detected in log (if auto-reset is enabled in settings)
2. Manual "Reset Counters" button in the top strip

**Chart data:** Two `ObservableCollection<DamageChartPoint>` (dealt / taken). One point appended per `DamageEvent`, each carrying `{ Timestamp, Amount, DamageType }`. Chart renders each segment's color from the damage type of that hit.

```csharp
record DamageChartPoint(DateTime Timestamp, int Amount, DamageType Type);
```

---

## UI Structure

### Theme
- Background: `#0a0e14`
- Panel: `#1a2233`
- Border: `#2a3a55`
- Text: `#c8d8f0`
- Accent: `#7eaaff`
- Applied via `ResourceDictionary` — consistent across all views

### Damage Type Colors
| Type | Color |
|---|---|
| EM | `#3a7bd5` (blue) |
| Thermal | `#cc3333` (red) |
| Kinetic | `#888888` (gray) |
| Explosive | `#d4a017` (yellow) |
| Unknown | `#ffffff` (white) |

### Top Strip (always visible)
- Character dropdown — populated by `ClientManager`; switches active `CombatSession`
- Current system name — hyperlink → `https://evemaps.dotlan.net/system/[SystemName]`
- Live DPS: dealt (green) / taken (red)
- "Reset Counters" button (icon + label)
- Gear icon → opens Settings flyout

### Tabs

| Tab | Content |
|---|---|
| ⚔ Combat | DPS chart + damage type breakdown bars |
| 👥 Pilots | Attacker leaderboard with zKillboard links |
| 📜 Log | Scrolling raw log stream |
| 🔔 Alerts | Notification/alert history |

### Combat Tab
Single chart area — dealt line rises above the horizontal center, taken line drops below it. Both lines use a segmented color approach: each EVE hit carries exactly one damage type, so each data point on the line is colored by its own type. The line transitions color between consecutive points of different types — no blending algorithm needed, the natural gradient between adjacent segments produces the mixed-color effect.

Below the chart, two stacked breakdown bars:
- **DEALT** bar (top): stacked EM/Thermal/Kinetic/Explosive segments + percentages + total damage + current DPS
- **TAKEN** bar (bottom): same layout

### Pilots Tab
Rows sorted descending by total damage taken from that attacker. Includes both player characters and NPCs (rats, drones, etc.) since both appear in combat logs.

- Attacker name
- Color-coded damage type bar (same style as combat tab bars)
- Total damage number
- External link icon → `https://zkillboard.com/search/[CharacterName]/` — shown for all entries; for NPCs the search will simply return no results, which is acceptable

A future improvement could tag NPC names (e.g. by checking for known NPC corporation suffixes) to hide the link for non-player entities, but this is out of scope for the initial version.

### Log Tab
Read-only `TextBox`, auto-scrolls to bottom. Scroll-lock: if user scrolls up manually, auto-scroll pauses. Resumes when user scrolls back to bottom.

### Alerts Tab
Scrollable list of `NotificationEvent` entries — system changes, warp drive events, criminal flags, session events. Each row shows timestamp + message text.

### Settings Flyout
Slides in from the right edge of the main window (no separate dialog).

| Setting | Control |
|---|---|
| Auto-reset on new login | Toggle switch |
| Show toast notifications | Toggle switch |
| Toast duration | Slider 2s–10s (disabled when toasts off) |

### Toast Overlay
WPF `Popup` anchored bottom-right. Max 3 toasts stacked vertically. Each auto-dismisses after the configured duration. Triggered by `NotificationService` when the toast toggle is on.

---

## Multi-Client Support

`ClientManager` maintains one `LogWatcher` per active character. The character dropdown in the top strip lists all discovered characters. Selecting a character switches the active `CombatSession` — all tabs update to reflect that session. Each `LogWatcher` continues tailing its file in the background regardless of which character is selected.

**New log file mid-session:** `FileSystemWatcher` on the Gamelogs directory detects `Created` events. The new file's header is read to identify the character — added to the dropdown if new, or silently continued under the existing entry if the same character.

---

## Error Handling

| Scenario | Behavior |
|---|---|
| EVE log folder missing | Inline warning banner in main window; polls every 5s |
| No active log files | Dropdown shows "No active sessions"; polls every 5s, switches to FileSystemWatcher when files appear |
| File locked by EVE | `FileShare.ReadWrite` handles it; silent retry on next `Changed` event if open fails |
| Malformed log line | `LogParser` returns null; `LogWatcher` discards silently |
| App closed mid-session | All in-memory state discarded; fresh start on next launch |
