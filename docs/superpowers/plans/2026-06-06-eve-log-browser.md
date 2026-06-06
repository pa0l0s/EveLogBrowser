# EVE Online Combat & Navigation Tracker — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a WPF/.NET 8 desktop application that tails EVE Online game logs in real-time to track combat DPS (by damage type), current system, attacker leaderboards, and system notifications — displayed in a dark EVE-themed tabbed UI.

**Architecture:** A pure static `LogParser` converts raw log lines to typed `LogLine` records; a background `LogWatcher` tails the file and batches lines to `CombatTracker`; `CombatTracker` holds the live `CombatSession` state and exposes observable properties that ViewModels bind to. All state is in-memory — no database.

**Tech Stack:** WPF / .NET 8, CommunityToolkit.Mvvm 8.x, LiveChartsCore.SkiaSharpView.WPF 2.x, xUnit 2.x, FluentAssertions 6.x

---

## File Map

```
EveLogBrowser/                         ← solution root
├── EveLogBrowser.sln
├── src/
│   └── EveLogBrowser/
│       ├── EveLogBrowser.csproj
│       ├── App.xaml + App.xaml.cs
│       ├── Models/
│       │   ├── LogLine.cs             ← abstract record hierarchy (all 5 subtypes)
│       │   ├── DamageTypes.cs         ← DamageType + DamageDirection enums
│       │   ├── DamageChartPoint.cs    ← chart data point
│       │   ├── AttackerRecord.cs
│       │   └── CombatSession.cs
│       ├── Parsing/
│       │   ├── LogParser.cs           ← pure static: string → LogLine?
│       │   ├── SessionDetector.cs     ← detects Listener:/Session Started: blocks
│       │   └── LogWatcher.cs          ← FileSystemWatcher wrapper, tail reader
│       ├── Services/
│       │   ├── CombatTracker.cs       ← accumulates events, calculates DPS
│       │   ├── ClientManager.cs       ← discovers log files, manages LogWatchers
│       │   └── NotificationService.cs ← filters alert-worthy LogLines
│       ├── ViewModels/
│       │   ├── TopStripViewModel.cs
│       │   ├── CombatViewModel.cs
│       │   ├── PilotsViewModel.cs
│       │   ├── LogViewModel.cs
│       │   ├── AlertsViewModel.cs
│       │   ├── SettingsViewModel.cs
│       │   └── MainViewModel.cs
│       ├── Views/
│       │   ├── MainWindow.xaml + .cs
│       │   ├── TopStripView.xaml + .cs
│       │   ├── CombatView.xaml + .cs
│       │   ├── PilotsView.xaml + .cs
│       │   ├── LogView.xaml + .cs
│       │   ├── AlertsView.xaml + .cs
│       │   └── SettingsPanel.xaml + .cs
│       ├── Controls/
│       │   ├── DamageBreakdownBar.xaml + .cs  ← reusable stacked-color bar
│       │   └── ToastHost.xaml + .cs           ← bottom-right toast container
│       └── Themes/
│           └── EveTheme.xaml
└── tests/
    └── EveLogBrowser.Tests/
        ├── EveLogBrowser.Tests.csproj
        ├── Parsing/
        │   ├── LogParserTests.cs
        │   └── SessionDetectorTests.cs
        └── Services/
            └── CombatTrackerTests.cs
```

---

## Task 1: Project Scaffold

**Files:**
- Create: `EveLogBrowser.sln`
- Create: `src/EveLogBrowser/EveLogBrowser.csproj`
- Create: `tests/EveLogBrowser.Tests/EveLogBrowser.Tests.csproj`

- [ ] **Step 1: Create solution and projects**

```powershell
cd D:\Source\claude\EveOnlineLogBrowser
dotnet new sln -n EveLogBrowser
dotnet new wpf -n EveLogBrowser -o src/EveLogBrowser
dotnet new xunit -n EveLogBrowser.Tests -o tests/EveLogBrowser.Tests
dotnet sln add src/EveLogBrowser/EveLogBrowser.csproj
dotnet sln add tests/EveLogBrowser.Tests/EveLogBrowser.Tests.csproj
dotnet add tests/EveLogBrowser.Tests/EveLogBrowser.Tests.csproj reference src/EveLogBrowser/EveLogBrowser.csproj
```

- [ ] **Step 2: Add NuGet packages to main project**

```powershell
dotnet add src/EveLogBrowser package CommunityToolkit.Mvvm --version 8.4.0
dotnet add src/EveLogBrowser package LiveChartsCore.SkiaSharpView.WPF --version 2.0.0-rc3
```

- [ ] **Step 3: Add NuGet packages to test project**

```powershell
dotnet add tests/EveLogBrowser.Tests package FluentAssertions --version 6.12.0
dotnet add tests/EveLogBrowser.Tests package xunit --version 2.9.3
dotnet add tests/EveLogBrowser.Tests package xunit.runner.visualstudio --version 2.8.2
```

- [ ] **Step 4: Verify the solution builds**

```powershell
dotnet build EveLogBrowser.sln
```

Expected: `Build succeeded. 0 Warning(s) 0 Error(s)`

- [ ] **Step 5: Commit**

```powershell
git add .
git commit -m "chore: scaffold WPF solution with test project and NuGet packages"
```

---

## Task 2: Core Models

**Files:**
- Create: `src/EveLogBrowser/Models/DamageTypes.cs`
- Create: `src/EveLogBrowser/Models/LogLine.cs`
- Create: `src/EveLogBrowser/Models/DamageChartPoint.cs`
- Create: `src/EveLogBrowser/Models/AttackerRecord.cs`
- Create: `src/EveLogBrowser/Models/CombatSession.cs`

- [ ] **Step 1: Create DamageTypes.cs**

```csharp
// src/EveLogBrowser/Models/DamageTypes.cs
namespace EveLogBrowser.Models;

public enum DamageType { EM, Thermal, Kinetic, Explosive, Unknown }
public enum DamageDirection { Dealt, Taken }
```

- [ ] **Step 2: Create LogLine.cs** (discriminated union via record inheritance)

```csharp
// src/EveLogBrowser/Models/LogLine.cs
namespace EveLogBrowser.Models;

public abstract record LogLine(DateTime Timestamp);

public record DamageDealtLine(
    DateTime Timestamp,
    string WeaponName,
    string TargetName,
    int Amount,
    DamageType DamageType) : LogLine(Timestamp);

public record DamageTakenLine(
    DateTime Timestamp,
    string AttackerName,
    int Amount,
    DamageType DamageType) : LogLine(Timestamp);

public record SystemChangeLine(
    DateTime Timestamp,
    string SystemName) : LogLine(Timestamp);

public record LoginLine(
    DateTime Timestamp,
    string CharacterName) : LogLine(Timestamp);

public record NotificationLine(
    DateTime Timestamp,
    string Message) : LogLine(Timestamp);
```

- [ ] **Step 3: Create DamageChartPoint.cs**

```csharp
// src/EveLogBrowser/Models/DamageChartPoint.cs
namespace EveLogBrowser.Models;

public record DamageChartPoint(DateTime Timestamp, int Amount, DamageType Type);
```

- [ ] **Step 4: Create AttackerRecord.cs**

```csharp
// src/EveLogBrowser/Models/AttackerRecord.cs
namespace EveLogBrowser.Models;

public class AttackerRecord
{
    public string Name { get; }
    public int TotalDamage { get; private set; }
    public Dictionary<DamageType, int> ByType { get; } = new();

    // Helper properties for XAML binding (enum keys can't be used as indexers in WPF bindings)
    public int EMDamage        => ByType.GetValueOrDefault(DamageType.EM);
    public int ThermalDamage   => ByType.GetValueOrDefault(DamageType.Thermal);
    public int KineticDamage   => ByType.GetValueOrDefault(DamageType.Kinetic);
    public int ExplosiveDamage => ByType.GetValueOrDefault(DamageType.Explosive);

    public AttackerRecord(string name) => Name = name;

    public void AddHit(int amount, DamageType type)
    {
        TotalDamage += amount;
        ByType[type] = ByType.GetValueOrDefault(type) + amount;
    }
}
```

- [ ] **Step 5: Create CombatSession.cs**

```csharp
// src/EveLogBrowser/Models/CombatSession.cs
namespace EveLogBrowser.Models;

public class CombatSession
{
    public string CharacterName { get; }
    public DateTime SessionStart { get; } = DateTime.UtcNow;
    public string CurrentSystem { get; set; } = "Unknown";
    public List<DamageTakenLine> DamageTaken { get; } = new();
    public List<DamageDealtLine> DamageDealt { get; } = new();
    public Dictionary<string, AttackerRecord> Attackers { get; } = new();

    public CombatSession(string characterName) => CharacterName = characterName;
}
```

- [ ] **Step 6: Verify build**

```powershell
dotnet build EveLogBrowser.sln
```

Expected: `Build succeeded.`

- [ ] **Step 7: Commit**

```powershell
git add src/EveLogBrowser/Models/
git commit -m "feat: add core domain models"
```

---

## Task 3: LogParser (TDD)

**Files:**
- Create: `src/EveLogBrowser/Parsing/LogParser.cs`
- Create: `tests/EveLogBrowser.Tests/Parsing/LogParserTests.cs`

> **Note:** EVE gamelog lines contain HTML color/font tags before the readable text. After stripping, combat lines follow the pattern `[amount] from [attacker] - [module]` (taken) or `[amount] to [target] - [module]` (dealt). Damage type is inferred from keywords in the module name. These patterns may need tuning after testing against real log files — the parser is designed so regex constants are easy to adjust.

- [ ] **Step 1: Write failing tests**

```csharp
// tests/EveLogBrowser.Tests/Parsing/LogParserTests.cs
using EveLogBrowser.Models;
using EveLogBrowser.Parsing;
using FluentAssertions;

namespace EveLogBrowser.Tests.Parsing;

public class LogParserTests
{
    [Fact]
    public void StripHtml_RemovesAllTags()
    {
        var input = "<font color=\"#ffcc0000\"><b>450</b></font> from <b>Guristas</b>";
        LogParser.StripHtml(input).Should().Be("450 from Guristas");
    }

    [Fact]
    public void ParseLine_DamageTaken_ReturnsCorrectRecord()
    {
        var line = "[ 2024.01.15 18:22:33 ] (combat) 120 from Guristas Cruiser - Kinetic Missile";
        var result = LogParser.ParseLine(line);
        result.Should().BeOfType<DamageTakenLine>()
            .Which.Should().BeEquivalentTo(new DamageTakenLine(
                new DateTime(2024, 1, 15, 18, 22, 33),
                "Guristas Cruiser",
                120,
                DamageType.Kinetic));
    }

    [Fact]
    public void ParseLine_DamageDealt_ReturnsCorrectRecord()
    {
        var line = "[ 2024.01.15 18:22:31 ] (combat) 450 to Guristas Frigate - Caldari Navy Scourge Heavy Missile";
        var result = LogParser.ParseLine(line);
        result.Should().BeOfType<DamageDealtLine>()
            .Which.Should().BeEquivalentTo(new DamageDealtLine(
                new DateTime(2024, 1, 15, 18, 22, 31),
                "Caldari Navy Scourge Heavy Missile",
                "Guristas Frigate",
                450,
                DamageType.Kinetic));
    }

    [Fact]
    public void ParseLine_DamageTaken_EmModule_ReturnsEM()
    {
        var line = "[ 2024.01.15 18:22:33 ] (combat) 80 from Guristas - Mjolnir Torpedo";
        var result = (DamageTakenLine)LogParser.ParseLine(line)!;
        result.DamageType.Should().Be(DamageType.EM);
    }

    [Fact]
    public void ParseLine_DamageTaken_ThermalModule_ReturnsThermal()
    {
        var line = "[ 2024.01.15 18:22:33 ] (combat) 90 from Rat - Inferno Heavy Missile";
        var result = (DamageTakenLine)LogParser.ParseLine(line)!;
        result.DamageType.Should().Be(DamageType.Thermal);
    }

    [Fact]
    public void ParseLine_DamageTaken_ExplosiveModule_ReturnsExplosive()
    {
        var line = "[ 2024.01.15 18:22:33 ] (combat) 90 from Rat - Nova Torpedo";
        var result = (DamageTakenLine)LogParser.ParseLine(line)!;
        result.DamageType.Should().Be(DamageType.Explosive);
    }

    [Fact]
    public void ParseLine_WithHtmlTags_StillParsesCorrectly()
    {
        var line = "[ 2024.01.15 18:22:33 ] (combat) <font color=\"#ffcc0000\"><b>120</b></font> from <b>Guristas</b> - Kinetic Missile";
        var result = LogParser.ParseLine(line);
        result.Should().BeOfType<DamageTakenLine>()
            .Which.Amount.Should().Be(120);
    }

    [Fact]
    public void ParseLine_Notification_ReturnsNotificationLine()
    {
        var line = "[ 2024.01.15 18:22:40 ] (notify) Warp drive active";
        var result = LogParser.ParseLine(line);
        result.Should().BeOfType<NotificationLine>()
            .Which.Message.Should().Be("Warp drive active");
    }

    [Fact]
    public void ParseLine_UnrecognisedLine_ReturnsNull()
    {
        var result = LogParser.ParseLine("This is not a valid log line");
        result.Should().BeNull();
    }

    [Fact]
    public void ParseLine_EmptyLine_ReturnsNull()
    {
        LogParser.ParseLine("").Should().BeNull();
        LogParser.ParseLine("   ").Should().BeNull();
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

```powershell
dotnet test tests/EveLogBrowser.Tests --filter "FullyQualifiedName~LogParserTests" -v minimal
```

Expected: compilation error (LogParser does not exist yet)

- [ ] **Step 3: Implement LogParser.cs**

```csharp
// src/EveLogBrowser/Parsing/LogParser.cs
using System.Text.RegularExpressions;
using EveLogBrowser.Models;

namespace EveLogBrowser.Parsing;

public static class LogParser
{
    private static readonly Regex HtmlTagRegex =
        new(@"<[^>]+>", RegexOptions.Compiled);

    // [ 2024.01.15 18:22:31 ] (category) message
    private static readonly Regex LineRegex =
        new(@"^\[ (\d{4}\.\d{2}\.\d{2} \d{2}:\d{2}:\d{2}) \] \((\w+)\) (.+)$",
            RegexOptions.Compiled);

    // "450 from Guristas Cruiser - Kinetic Missile"
    private static readonly Regex DamageTakenRegex =
        new(@"^(\d+) from (.+?) - (.+)$", RegexOptions.Compiled);

    // "450 to Guristas Frigate - Heavy Missile"
    private static readonly Regex DamageDealtRegex =
        new(@"^(\d+) to (.+?) - (.+)$", RegexOptions.Compiled);

    public static string StripHtml(string input) =>
        HtmlTagRegex.Replace(input, string.Empty).Trim();

    public static LogLine? ParseLine(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;

        var stripped = StripHtml(raw);
        var lineMatch = LineRegex.Match(stripped);
        if (!lineMatch.Success) return null;

        var timestamp = DateTime.ParseExact(
            lineMatch.Groups[1].Value, "yyyy.MM.dd HH:mm:ss",
            System.Globalization.CultureInfo.InvariantCulture);
        var category = lineMatch.Groups[2].Value;
        var body = lineMatch.Groups[3].Value.Trim();

        return category switch
        {
            "combat" => ParseCombat(timestamp, body),
            "notify" => new NotificationLine(timestamp, body),
            _ => new NotificationLine(timestamp, body)
        };
    }

    private static LogLine? ParseCombat(DateTime timestamp, string body)
    {
        var taken = DamageTakenRegex.Match(body);
        if (taken.Success)
        {
            var amount = int.Parse(taken.Groups[1].Value);
            var attacker = taken.Groups[2].Value;
            var module = taken.Groups[3].Value;
            return new DamageTakenLine(timestamp, attacker, amount, ExtractDamageType(module));
        }

        var dealt = DamageDealtRegex.Match(body);
        if (dealt.Success)
        {
            var amount = int.Parse(dealt.Groups[1].Value);
            var target = dealt.Groups[2].Value;
            var module = dealt.Groups[3].Value;
            return new DamageDealtLine(timestamp, module, target, amount, ExtractDamageType(module));
        }

        return null;
    }

    private static DamageType ExtractDamageType(string moduleName)
    {
        var lower = moduleName.ToLowerInvariant();
        // EM: Mjolnir, EMP, Plasma, Gamma, Electron
        if (lower.Contains("mjolnir") || lower.Contains("emp") ||
            lower.Contains("plasma") || lower.Contains("gamma") ||
            lower.Contains("electron") || lower.Contains(" em ") ||
            lower.StartsWith("em "))
            return DamageType.EM;
        // Thermal: Inferno, Hellfire, Conflagration
        if (lower.Contains("inferno") || lower.Contains("hellfire") ||
            lower.Contains("conflagr") || lower.Contains("thermal"))
            return DamageType.Thermal;
        // Kinetic: Scourge, Thunderbolt, Barrage, Phased Plasma
        if (lower.Contains("scourge") || lower.Contains("thunderbolt") ||
            lower.Contains("barrage") || lower.Contains("kinetic"))
            return DamageType.Kinetic;
        // Explosive: Nova, Tremor, Quake, Hail
        if (lower.Contains("nova") || lower.Contains("tremor") ||
            lower.Contains("quake") || lower.Contains("hail") ||
            lower.Contains("explos"))
            return DamageType.Explosive;

        return DamageType.Unknown;
    }
}
```

- [ ] **Step 4: Run tests to verify they pass**

```powershell
dotnet test tests/EveLogBrowser.Tests --filter "FullyQualifiedName~LogParserTests" -v minimal
```

Expected: all tests pass (0 failures)

- [ ] **Step 5: Commit**

```powershell
git add src/EveLogBrowser/Parsing/LogParser.cs tests/EveLogBrowser.Tests/Parsing/LogParserTests.cs
git commit -m "feat: implement LogParser with damage type extraction (TDD)"
```

---

## Task 4: SessionDetector (TDD)

**Files:**
- Create: `src/EveLogBrowser/Parsing/SessionDetector.cs`
- Create: `tests/EveLogBrowser.Tests/Parsing/SessionDetectorTests.cs`

- [ ] **Step 1: Write failing tests**

```csharp
// tests/EveLogBrowser.Tests/Parsing/SessionDetectorTests.cs
using EveLogBrowser.Parsing;
using FluentAssertions;

namespace EveLogBrowser.Tests.Parsing;

public class SessionDetectorTests
{
    private static readonly string[] HeaderLines =
    [
        "------------------------------------------------------------",
        "  Gamelog",
        "  Listener: MyCharacter",
        "  Session Started: 2024.01.15 18:00:00",
        "------------------------------------------------------------"
    ];

    [Fact]
    public void TryExtractCharacterName_ValidHeader_ReturnsName()
    {
        SessionDetector.TryExtractCharacterName(HeaderLines, out var name).Should().BeTrue();
        name.Should().Be("MyCharacter");
    }

    [Fact]
    public void TryExtractCharacterName_NoListenerLine_ReturnsFalse()
    {
        var lines = new[] { "some random content", "no header here" };
        SessionDetector.TryExtractCharacterName(lines, out var name).Should().BeFalse();
        name.Should().BeNull();
    }

    [Fact]
    public void IsNewLoginBlock_ValidHeader_ReturnsTrue()
    {
        SessionDetector.IsNewLoginBlock(HeaderLines).Should().BeTrue();
    }

    [Fact]
    public void IsNewLoginBlock_RandomLines_ReturnsFalse()
    {
        var lines = new[] { "[ 2024.01.15 18:22:31 ] (combat) 450 to target - weapon" };
        SessionDetector.IsNewLoginBlock(lines).Should().BeFalse();
    }

    [Fact]
    public void TryExtractSessionStart_ValidHeader_ReturnsDateTime()
    {
        SessionDetector.TryExtractSessionStart(HeaderLines, out var dt).Should().BeTrue();
        dt.Should().Be(new DateTime(2024, 1, 15, 18, 0, 0));
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

```powershell
dotnet test tests/EveLogBrowser.Tests --filter "FullyQualifiedName~SessionDetectorTests" -v minimal
```

Expected: compilation error

- [ ] **Step 3: Implement SessionDetector.cs**

```csharp
// src/EveLogBrowser/Parsing/SessionDetector.cs
using System.Text.RegularExpressions;

namespace EveLogBrowser.Parsing;

public static class SessionDetector
{
    private static readonly Regex ListenerRegex =
        new(@"^\s+Listener:\s+(.+)$", RegexOptions.Compiled);

    private static readonly Regex SessionStartRegex =
        new(@"^\s+Session Started:\s+(\d{4}\.\d{2}\.\d{2} \d{2}:\d{2}:\d{2})$",
            RegexOptions.Compiled);

    public static bool TryExtractCharacterName(IEnumerable<string> lines, out string? name)
    {
        foreach (var line in lines)
        {
            var match = ListenerRegex.Match(line);
            if (match.Success)
            {
                name = match.Groups[1].Value.Trim();
                return true;
            }
        }
        name = null;
        return false;
    }

    public static bool TryExtractSessionStart(IEnumerable<string> lines, out DateTime sessionStart)
    {
        foreach (var line in lines)
        {
            var match = SessionStartRegex.Match(line);
            if (match.Success)
            {
                sessionStart = DateTime.ParseExact(
                    match.Groups[1].Value, "yyyy.MM.dd HH:mm:ss",
                    System.Globalization.CultureInfo.InvariantCulture);
                return true;
            }
        }
        sessionStart = default;
        return false;
    }

    public static bool IsNewLoginBlock(IEnumerable<string> lines)
    {
        var lineList = lines.ToList();
        return lineList.Any(l => ListenerRegex.IsMatch(l)) &&
               lineList.Any(l => SessionStartRegex.IsMatch(l));
    }
}
```

- [ ] **Step 4: Run tests to verify they pass**

```powershell
dotnet test tests/EveLogBrowser.Tests --filter "FullyQualifiedName~SessionDetectorTests" -v minimal
```

Expected: all pass

- [ ] **Step 5: Commit**

```powershell
git add src/EveLogBrowser/Parsing/SessionDetector.cs tests/EveLogBrowser.Tests/Parsing/SessionDetectorTests.cs
git commit -m "feat: implement SessionDetector (TDD)"
```

---

## Task 5: LogWatcher (file tailing)

**Files:**
- Create: `src/EveLogBrowser/Parsing/LogWatcher.cs`

> LogWatcher is a background file-tail reader. It wraps FileSystemWatcher for change events, reads up to 100 new lines per event, strips HTML via LogParser, and raises a `LinesReceived` event with the batch. No unit test here — integration would require real file I/O. Manual verification is described in the steps below.

- [ ] **Step 1: Implement LogWatcher.cs**

```csharp
// src/EveLogBrowser/Parsing/LogWatcher.cs
using System.IO;
using System.Text;

namespace EveLogBrowser.Parsing;

public sealed class LogWatcher : IDisposable
{
    private readonly string _filePath;
    private FileSystemWatcher? _watcher;
    private long _lastPosition;
    private const int MaxLinesPerBatch = 100;

    public event EventHandler<IReadOnlyList<string>>? LinesReceived;
    public event EventHandler? NewLoginDetected;

    public string FilePath => _filePath;

    public LogWatcher(string filePath)
    {
        _filePath = filePath;
    }

    public void Start()
    {
        // Seek to end so we only read new lines (not entire history)
        if (File.Exists(_filePath))
            _lastPosition = new FileInfo(_filePath).Length;

        var dir = Path.GetDirectoryName(_filePath)!;
        var filename = Path.GetFileName(_filePath);

        _watcher = new FileSystemWatcher(dir, filename)
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size,
            EnableRaisingEvents = true
        };
        _watcher.Changed += OnFileChanged;
    }

    private void OnFileChanged(object sender, FileSystemEventArgs e)
    {
        try
        {
            var lines = ReadNewLines();
            if (lines.Count == 0) return;

            // Check for new login block in the batch
            if (SessionDetector.IsNewLoginBlock(lines))
                NewLoginDetected?.Invoke(this, EventArgs.Empty);

            LinesReceived?.Invoke(this, lines);
        }
        catch (IOException)
        {
            // File temporarily locked by EVE — will retry on next Changed event
        }
    }

    private List<string> ReadNewLines()
    {
        var lines = new List<string>(MaxLinesPerBatch);

        using var stream = new FileStream(
            _filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        stream.Seek(_lastPosition, SeekOrigin.Begin);

        // Detect encoding: UTF-16 LE BOM = FF FE
        Encoding encoding = Encoding.UTF8;
        if (_lastPosition == 0)
        {
            var bom = new byte[2];
            if (stream.Read(bom, 0, 2) == 2 && bom[0] == 0xFF && bom[1] == 0xFE)
                encoding = Encoding.Unicode;
            stream.Seek(_lastPosition, SeekOrigin.Begin);
        }

        using var reader = new StreamReader(stream, encoding, detectEncodingFromByteOrderMarks: true);

        while (lines.Count < MaxLinesPerBatch)
        {
            var line = reader.ReadLine();
            if (line == null) break;
            lines.Add(line);
        }

        _lastPosition = stream.Position;
        return lines;
    }

    public void Dispose()
    {
        _watcher?.Dispose();
    }
}
```

- [ ] **Step 2: Verify build**

```powershell
dotnet build EveLogBrowser.sln
```

Expected: `Build succeeded.`

- [ ] **Step 3: Commit**

```powershell
git add src/EveLogBrowser/Parsing/LogWatcher.cs
git commit -m "feat: implement LogWatcher with batch file tailing"
```

---

## Task 6: CombatTracker (TDD)

**Files:**
- Create: `src/EveLogBrowser/Services/CombatTracker.cs`
- Create: `tests/EveLogBrowser.Tests/Services/CombatTrackerTests.cs`

- [ ] **Step 1: Write failing tests**

```csharp
// tests/EveLogBrowser.Tests/Services/CombatTrackerTests.cs
using EveLogBrowser.Models;
using EveLogBrowser.Services;
using FluentAssertions;

namespace EveLogBrowser.Tests.Services;

public class CombatTrackerTests
{
    private static DamageTakenLine MakeTaken(int amount, DamageType type, DateTime? at = null) =>
        new(at ?? DateTime.UtcNow, "Attacker", amount, type);

    private static DamageDealtLine MakeDealt(int amount, DamageType type, DateTime? at = null) =>
        new(at ?? DateTime.UtcNow, "Weapon", "Target", amount, type);

    [Fact]
    public void AddTakenHit_IncrementsTotal()
    {
        var tracker = new CombatTracker("Char");
        tracker.ProcessLine(MakeTaken(100, DamageType.Kinetic));
        tracker.GetTotalTaken().Should().Be(100);
    }

    [Fact]
    public void AddDealtHit_IncrementsTotal()
    {
        var tracker = new CombatTracker("Char");
        tracker.ProcessLine(MakeDealt(200, DamageType.EM));
        tracker.GetTotalDealt().Should().Be(200);
    }

    [Fact]
    public void GetTotalByType_CountsCorrectly()
    {
        var tracker = new CombatTracker("Char");
        tracker.ProcessLine(MakeTaken(100, DamageType.Kinetic));
        tracker.ProcessLine(MakeTaken(50, DamageType.Kinetic));
        tracker.ProcessLine(MakeTaken(80, DamageType.Thermal));
        tracker.GetTotalTakenByType(DamageType.Kinetic).Should().Be(150);
        tracker.GetTotalTakenByType(DamageType.Thermal).Should().Be(80);
        tracker.GetTotalTakenByType(DamageType.EM).Should().Be(0);
    }

    [Fact]
    public void GetRollingDps_Only10SecondWindow()
    {
        var tracker = new CombatTracker("Char");
        var old = DateTime.UtcNow - TimeSpan.FromSeconds(15);
        var recent = DateTime.UtcNow - TimeSpan.FromSeconds(5);
        tracker.ProcessLine(MakeDealt(1000, DamageType.Kinetic, old));
        tracker.ProcessLine(MakeDealt(200, DamageType.Kinetic, recent));
        // Only recent hit counts in 10s window; 200/10 = 20
        tracker.GetRollingDealtDps().Should().Be(20);
    }

    [Fact]
    public void Reset_ClearsAllData()
    {
        var tracker = new CombatTracker("Char");
        tracker.ProcessLine(MakeTaken(500, DamageType.EM));
        tracker.ProcessLine(MakeDealt(300, DamageType.Thermal));
        tracker.Reset();
        tracker.GetTotalTaken().Should().Be(0);
        tracker.GetTotalDealt().Should().Be(0);
    }

    [Fact]
    public void GetAttackers_SortedByTotalDamage()
    {
        var tracker = new CombatTracker("Char");
        tracker.ProcessLine(new DamageTakenLine(DateTime.UtcNow, "Bob", 300, DamageType.Kinetic));
        tracker.ProcessLine(new DamageTakenLine(DateTime.UtcNow, "Alice", 500, DamageType.EM));
        tracker.ProcessLine(new DamageTakenLine(DateTime.UtcNow, "Bob", 200, DamageType.Thermal));
        var attackers = tracker.GetAttackersSortedByDamage();
        attackers[0].Name.Should().Be("Bob");
        attackers[0].TotalDamage.Should().Be(500);
        attackers[1].Name.Should().Be("Alice");
    }

    [Fact]
    public void UpdateSystem_ChangesCurrentSystem()
    {
        var tracker = new CombatTracker("Char");
        tracker.ProcessLine(new SystemChangeLine(DateTime.UtcNow, "Jita"));
        tracker.CurrentSystem.Should().Be("Jita");
    }
}
```

- [ ] **Step 2: Run to verify compilation failure**

```powershell
dotnet test tests/EveLogBrowser.Tests --filter "FullyQualifiedName~CombatTrackerTests" -v minimal
```

Expected: compilation error

- [ ] **Step 3: Implement CombatTracker.cs**

```csharp
// src/EveLogBrowser/Services/CombatTracker.cs
using System.Collections.ObjectModel;
using EveLogBrowser.Models;

namespace EveLogBrowser.Services;

public class CombatTracker
{
    private readonly object _lock = new();
    private readonly List<DamageTakenLine> _taken = new();
    private readonly List<DamageDealtLine> _dealt = new();
    private readonly Dictionary<string, AttackerRecord> _attackers = new();

    public string CharacterName { get; }
    public string CurrentSystem { get; private set; } = "Unknown";

    // Events raised on the background thread — subscribers must dispatch to UI thread themselves
    public event EventHandler<DamageChartPoint>? DealtHit;
    public event EventHandler<DamageChartPoint>? TakenHit;
    public event EventHandler? SessionReset;

    public CombatTracker(string characterName) => CharacterName = characterName;

    public void ProcessLine(LogLine line)
    {
        switch (line)
        {
            case DamageTakenLine taken:
                lock (_lock)
                {
                    _taken.Add(taken);
                    if (!_attackers.TryGetValue(taken.AttackerName, out var rec))
                    {
                        rec = new AttackerRecord(taken.AttackerName);
                        _attackers[taken.AttackerName] = rec;
                    }
                    rec.AddHit(taken.Amount, taken.DamageType);
                }
                TakenHit?.Invoke(this, new DamageChartPoint(taken.Timestamp, taken.Amount, taken.DamageType));
                break;

            case DamageDealtLine dealt:
                lock (_lock) { _dealt.Add(dealt); }
                DealtHit?.Invoke(this, new DamageChartPoint(dealt.Timestamp, dealt.Amount, dealt.DamageType));
                break;

            case SystemChangeLine sys:
                CurrentSystem = sys.SystemName;
                break;
        }
    }

    public int GetTotalTaken()
    {
        lock (_lock) return _taken.Sum(t => t.Amount);
    }

    public int GetTotalDealt()
    {
        lock (_lock) return _dealt.Sum(d => d.Amount);
    }

    public int GetTotalTakenByType(DamageType type)
    {
        lock (_lock) return _taken.Where(t => t.DamageType == type).Sum(t => t.Amount);
    }

    public int GetTotalDealtByType(DamageType type)
    {
        lock (_lock) return _dealt.Where(d => d.DamageType == type).Sum(d => d.Amount);
    }

    public int GetRollingDealtDps()
    {
        var cutoff = DateTime.UtcNow - TimeSpan.FromSeconds(10);
        lock (_lock)
            return _dealt.Where(d => d.Timestamp >= cutoff).Sum(d => d.Amount) / 10;
    }

    public int GetRollingTakenDps()
    {
        var cutoff = DateTime.UtcNow - TimeSpan.FromSeconds(10);
        lock (_lock)
            return _taken.Where(t => t.Timestamp >= cutoff).Sum(t => t.Amount) / 10;
    }

    public List<AttackerRecord> GetAttackersSortedByDamage()
    {
        lock (_lock)
            return _attackers.Values.OrderByDescending(a => a.TotalDamage).ToList();
    }

    public void Reset()
    {
        lock (_lock)
        {
            _taken.Clear();
            _dealt.Clear();
            _attackers.Clear();
        }
        SessionReset?.Invoke(this, EventArgs.Empty);
    }
}
```

- [ ] **Step 4: Run tests to verify they pass**

```powershell
dotnet test tests/EveLogBrowser.Tests --filter "FullyQualifiedName~CombatTrackerTests" -v minimal
```

Expected: all pass

- [ ] **Step 5: Commit**

```powershell
git add src/EveLogBrowser/Services/CombatTracker.cs tests/EveLogBrowser.Tests/Services/CombatTrackerTests.cs
git commit -m "feat: implement CombatTracker with DPS calculation (TDD)"
```

---

## Task 7: ClientManager + NotificationService

**Files:**
- Create: `src/EveLogBrowser/Services/ClientManager.cs`
- Create: `src/EveLogBrowser/Services/NotificationService.cs`

- [ ] **Step 1: Implement ClientManager.cs**

```csharp
// src/EveLogBrowser/Services/ClientManager.cs
using System.IO;
using EveLogBrowser.Parsing;

namespace EveLogBrowser.Services;

public sealed class ClientManager : IDisposable
{
    private static readonly string LogDirectory =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "EVE", "logs", "Gamelogs");

    private readonly Dictionary<string, (CombatTracker tracker, LogWatcher watcher)> _clients = new();
    private readonly System.Timers.Timer _pollTimer;
    private FileSystemWatcher? _dirWatcher;

    public event EventHandler<CombatTracker>? ClientAdded;
    public bool LogDirectoryExists => Directory.Exists(LogDirectory);

    public ClientManager()
    {
        _pollTimer = new System.Timers.Timer(5000);
        _pollTimer.Elapsed += (_, _) => ScanForNewFiles();
    }

    public void Start()
    {
        if (!LogDirectoryExists)
        {
            _pollTimer.Start(); // Poll until directory appears
            return;
        }

        ScanForNewFiles();
        WatchDirectory();
    }

    private void WatchDirectory()
    {
        _dirWatcher = new FileSystemWatcher(LogDirectory, "*.txt")
        {
            EnableRaisingEvents = true
        };
        _dirWatcher.Created += (_, e) => TryAddFile(e.FullPath);
    }

    private void ScanForNewFiles()
    {
        if (!LogDirectoryExists) return;

        _pollTimer.Stop();
        if (_dirWatcher == null) WatchDirectory();

        var cutoff = DateTime.Now - TimeSpan.FromHours(24);
        var files = Directory.GetFiles(LogDirectory, "*.txt")
            .Where(f => File.GetLastWriteTime(f) >= cutoff);

        foreach (var file in files)
            TryAddFile(file);
    }

    private void TryAddFile(string filePath)
    {
        try
        {
            var headerLines = ReadHeaderLines(filePath);
            if (!SessionDetector.TryExtractCharacterName(headerLines, out var name) || name == null)
                return;
            if (_clients.ContainsKey(name)) return;

            var tracker = new CombatTracker(name);
            var watcher = new LogWatcher(filePath);

            watcher.LinesReceived += (_, lines) =>
            {
                foreach (var line in lines)
                {
                    var parsed = LogParser.ParseLine(line);
                    if (parsed != null)
                        tracker.ProcessLine(parsed);
                }
            };

            watcher.NewLoginDetected += (_, _) =>
            {
                // Notify tracker — auto-reset is handled at VM layer based on settings
            };

            _clients[name] = (tracker, watcher);
            watcher.Start();
            ClientAdded?.Invoke(this, tracker);
        }
        catch (IOException) { /* File locked — skip */ }
    }

    private static string[] ReadHeaderLines(string filePath)
    {
        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream, detectEncodingFromByteOrderMarks: true);
        var lines = new List<string>();
        for (int i = 0; i < 10 && !reader.EndOfStream; i++)
        {
            var l = reader.ReadLine();
            if (l != null) lines.Add(l);
        }
        return lines.ToArray();
    }

    public IReadOnlyList<CombatTracker> GetAllTrackers() =>
        _clients.Values.Select(c => c.tracker).ToList();

    public void Dispose()
    {
        _pollTimer.Dispose();
        _dirWatcher?.Dispose();
        foreach (var (_, watcher) in _clients.Values)
            watcher.Dispose();
    }
}
```

- [ ] **Step 2: Implement NotificationService.cs**

```csharp
// src/EveLogBrowser/Services/NotificationService.cs
using EveLogBrowser.Models;

namespace EveLogBrowser.Services;

public class NotificationService
{
    private static readonly HashSet<string> AlertKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "warp", "criminal", "suspect", "kill right", "session change",
        "capsuleer", "aggression", "timer", "jump"
    };

    public event EventHandler<NotificationLine>? AlertRaised;

    public void ProcessLine(LogLine line)
    {
        if (line is not NotificationLine notification) return;
        if (AlertKeywords.Any(k => notification.Message.Contains(k, StringComparison.OrdinalIgnoreCase)))
            AlertRaised?.Invoke(this, notification);
    }
}
```

- [ ] **Step 3: Verify build**

```powershell
dotnet build EveLogBrowser.sln
```

Expected: `Build succeeded.`

- [ ] **Step 4: Commit**

```powershell
git add src/EveLogBrowser/Services/
git commit -m "feat: implement ClientManager and NotificationService"
```

---

## Task 8: EVE Theme + App Entry Point

**Files:**
- Create: `src/EveLogBrowser/Themes/EveTheme.xaml`
- Modify: `src/EveLogBrowser/App.xaml`
- Modify: `src/EveLogBrowser/App.xaml.cs`

- [ ] **Step 1: Create EveTheme.xaml**

```xml
<!-- src/EveLogBrowser/Themes/EveTheme.xaml -->
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

    <!-- Colors -->
    <Color x:Key="ColorBackground">#0a0e14</Color>
    <Color x:Key="ColorPanel">#1a2233</Color>
    <Color x:Key="ColorBorder">#2a3a55</Color>
    <Color x:Key="ColorText">#c8d8f0</Color>
    <Color x:Key="ColorAccent">#7eaaff</Color>
    <Color x:Key="ColorDealt">#4caf50</Color>
    <Color x:Key="ColorTaken">#ff4444</Color>
    <Color x:Key="ColorEM">#3a7bd5</Color>
    <Color x:Key="ColorThermal">#cc3333</Color>
    <Color x:Key="ColorKinetic">#888888</Color>
    <Color x:Key="ColorExplosive">#d4a017</Color>

    <!-- Brushes -->
    <SolidColorBrush x:Key="BrushBackground" Color="{StaticResource ColorBackground}"/>
    <SolidColorBrush x:Key="BrushPanel"      Color="{StaticResource ColorPanel}"/>
    <SolidColorBrush x:Key="BrushBorder"     Color="{StaticResource ColorBorder}"/>
    <SolidColorBrush x:Key="BrushText"       Color="{StaticResource ColorText}"/>
    <SolidColorBrush x:Key="BrushAccent"     Color="{StaticResource ColorAccent}"/>
    <SolidColorBrush x:Key="BrushDealt"      Color="{StaticResource ColorDealt}"/>
    <SolidColorBrush x:Key="BrushTaken"      Color="{StaticResource ColorTaken}"/>
    <SolidColorBrush x:Key="BrushEM"         Color="{StaticResource ColorEM}"/>
    <SolidColorBrush x:Key="BrushThermal"    Color="{StaticResource ColorThermal}"/>
    <SolidColorBrush x:Key="BrushKinetic"    Color="{StaticResource ColorKinetic}"/>
    <SolidColorBrush x:Key="BrushExplosive"  Color="{StaticResource ColorExplosive}"/>

    <!-- Base styles -->
    <Style TargetType="Window">
        <Setter Property="Background" Value="{StaticResource BrushBackground}"/>
        <Setter Property="Foreground" Value="{StaticResource BrushText}"/>
        <Setter Property="FontFamily" Value="Consolas, Segoe UI"/>
        <Setter Property="FontSize"   Value="12"/>
    </Style>

    <Style TargetType="TextBlock">
        <Setter Property="Foreground" Value="{StaticResource BrushText}"/>
        <Setter Property="FontFamily" Value="Consolas, Segoe UI"/>
    </Style>

    <Style TargetType="Border" x:Key="PanelBorder">
        <Setter Property="Background"       Value="{StaticResource BrushPanel}"/>
        <Setter Property="BorderBrush"      Value="{StaticResource BrushBorder}"/>
        <Setter Property="BorderThickness"  Value="1"/>
        <Setter Property="CornerRadius"     Value="3"/>
        <Setter Property="Padding"          Value="8"/>
    </Style>

    <Style TargetType="Button" x:Key="IconButton">
        <Setter Property="Background"   Value="Transparent"/>
        <Setter Property="BorderBrush"  Value="{StaticResource BrushBorder}"/>
        <Setter Property="Foreground"   Value="{StaticResource BrushAccent}"/>
        <Setter Property="Padding"      Value="6,3"/>
        <Setter Property="Cursor"       Value="Hand"/>
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="Button">
                    <Border Background="{TemplateBinding Background}"
                            BorderBrush="{TemplateBinding BorderBrush}"
                            BorderThickness="1" CornerRadius="3"
                            Padding="{TemplateBinding Padding}">
                        <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property="IsMouseOver" Value="True">
                            <Setter Property="Background" Value="{StaticResource BrushPanel}"/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType="ComboBox">
        <Setter Property="Background"  Value="{StaticResource BrushPanel}"/>
        <Setter Property="Foreground"  Value="{StaticResource BrushText}"/>
        <Setter Property="BorderBrush" Value="{StaticResource BrushBorder}"/>
    </Style>

    <Style TargetType="ScrollBar">
        <Setter Property="Background" Value="{StaticResource BrushBackground}"/>
    </Style>

    <Style TargetType="TabControl">
        <Setter Property="Background"   Value="{StaticResource BrushBackground}"/>
        <Setter Property="BorderBrush"  Value="{StaticResource BrushBorder}"/>
    </Style>

    <Style TargetType="TabItem">
        <Setter Property="Foreground"        Value="{StaticResource BrushText}"/>
        <Setter Property="Background"        Value="{StaticResource BrushPanel}"/>
        <Setter Property="BorderBrush"       Value="{StaticResource BrushBorder}"/>
        <Setter Property="Padding"           Value="10,5"/>
        <Style.Triggers>
            <Trigger Property="IsSelected" Value="True">
                <Setter Property="Foreground" Value="{StaticResource BrushAccent}"/>
            </Trigger>
        </Style.Triggers>
    </Style>
</ResourceDictionary>
```

- [ ] **Step 2: Update App.xaml to merge the theme**

```xml
<!-- src/EveLogBrowser/App.xaml -->
<Application x:Class="EveLogBrowser.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             StartupUri="Views/MainWindow.xaml">
    <Application.Resources>
        <ResourceDictionary>
            <ResourceDictionary.MergedDictionaries>
                <ResourceDictionary Source="Themes/EveTheme.xaml"/>
            </ResourceDictionary.MergedDictionaries>
        </ResourceDictionary>
    </Application.Resources>
</Application>
```

- [ ] **Step 3: Update App.xaml.cs to initialise LiveCharts and wire services**

```csharp
// src/EveLogBrowser/App.xaml.cs
using System.Windows;
using EveLogBrowser.Services;
using EveLogBrowser.ViewModels;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;

namespace EveLogBrowser;

public partial class App : Application
{
    public static ClientManager ClientManager { get; private set; } = null!;
    public static NotificationService NotificationService { get; private set; } = null!;
    public static SettingsViewModel Settings { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        LiveCharts.Configure(config => config
            .AddSkiaSharp()
            .AddDefaultMappers());

        Settings = new SettingsViewModel();
        Settings.Load();

        NotificationService = new NotificationService();
        ClientManager = new ClientManager();

        // Wire notifications through ClientManager
        ClientManager.ClientAdded += (_, tracker) =>
        {
            tracker.SessionReset += (_, _) => { /* handled in ViewModels */ };
        };

        ClientManager.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        ClientManager.Dispose();
        base.OnExit(e);
    }
}
```

- [ ] **Step 4: Verify build**

```powershell
dotnet build EveLogBrowser.sln
```

Expected: `Build succeeded.`

- [ ] **Step 5: Commit**

```powershell
git add src/EveLogBrowser/Themes/ src/EveLogBrowser/App.xaml src/EveLogBrowser/App.xaml.cs
git commit -m "feat: add EVE dark theme and app startup wiring"
```

---

## Task 9: SettingsViewModel + Persistence

**Files:**
- Create: `src/EveLogBrowser/ViewModels/SettingsViewModel.cs`

- [ ] **Step 1: Implement SettingsViewModel.cs**

```csharp
// src/EveLogBrowser/ViewModels/SettingsViewModel.cs
using System.IO;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;

namespace EveLogBrowser.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "EveLogBrowser", "settings.json");

    [ObservableProperty] private bool _autoResetOnNewLogin = true;
    [ObservableProperty] private bool _showToastNotifications = true;
    [ObservableProperty] private int _toastDurationSeconds = 5;

    public void Load()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return;
            var json = File.ReadAllText(SettingsPath);
            var dto = JsonSerializer.Deserialize<SettingsDto>(json);
            if (dto == null) return;
            AutoResetOnNewLogin = dto.AutoResetOnNewLogin;
            ShowToastNotifications = dto.ShowToastNotifications;
            ToastDurationSeconds = dto.ToastDurationSeconds;
        }
        catch (Exception) { /* Use defaults on any error */ }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            var json = JsonSerializer.Serialize(new SettingsDto(
                AutoResetOnNewLogin, ShowToastNotifications, ToastDurationSeconds));
            File.WriteAllText(SettingsPath, json);
        }
        catch (Exception) { /* Ignore save failures */ }
    }

    private record SettingsDto(bool AutoResetOnNewLogin, bool ShowToastNotifications, int ToastDurationSeconds);
}
```

- [ ] **Step 2: Verify build**

```powershell
dotnet build EveLogBrowser.sln
```

- [ ] **Step 3: Commit**

```powershell
git add src/EveLogBrowser/ViewModels/SettingsViewModel.cs
git commit -m "feat: add SettingsViewModel with JSON persistence"
```

---

## Task 10: TopStrip + MainViewModel + SettingsPanel View

**Files:**
- Create: `src/EveLogBrowser/ViewModels/TopStripViewModel.cs`
- Create: `src/EveLogBrowser/ViewModels/MainViewModel.cs`
- Create: `src/EveLogBrowser/Views/TopStripView.xaml` + `.cs`
- Create: `src/EveLogBrowser/Views/SettingsPanel.xaml` + `.cs`

- [ ] **Step 1: Implement TopStripViewModel.cs**

```csharp
// src/EveLogBrowser/ViewModels/TopStripViewModel.cs
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveLogBrowser.Services;

namespace EveLogBrowser.ViewModels;

public partial class TopStripViewModel : ObservableObject
{
    private readonly SettingsViewModel _settings;
    private CombatTracker? _activeTracker;
    private readonly System.Windows.Threading.DispatcherTimer _dpsTimer;

    public ObservableCollection<string> Characters { get; } = new();

    [ObservableProperty] private string? _selectedCharacter;
    [ObservableProperty] private string _currentSystem = "Unknown";
    [ObservableProperty] private int _dealtDps;
    [ObservableProperty] private int _takenDps;
    [ObservableProperty] private bool _settingsOpen;
    [ObservableProperty] private bool _logDirectoryMissing;

    public string DotlanUrl => $"https://evemaps.dotlan.net/system/{Uri.EscapeDataString(CurrentSystem)}";

    public TopStripViewModel(SettingsViewModel settings)
    {
        _settings = settings;
        _dpsTimer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _dpsTimer.Tick += OnDpsTick;
        _dpsTimer.Start();

        App.ClientManager.ClientAdded += (_, tracker) =>
        {
            Application.Current.Dispatcher.InvokeAsync(() =>
            {
                if (!Characters.Contains(tracker.CharacterName))
                    Characters.Add(tracker.CharacterName);
                if (SelectedCharacter == null)
                    SelectedCharacter = tracker.CharacterName;
            });
        };

        LogDirectoryMissing = !App.ClientManager.LogDirectoryExists;
    }

    partial void OnSelectedCharacterChanged(string? value)
    {
        _activeTracker = value == null ? null
            : App.ClientManager.GetAllTrackers().FirstOrDefault(t => t.CharacterName == value);
        CurrentSystem = _activeTracker?.CurrentSystem ?? "Unknown";
    }

    private void OnDpsTick(object? sender, EventArgs e)
    {
        if (_activeTracker == null) return;
        DealtDps = _activeTracker.GetRollingDealtDps();
        TakenDps = _activeTracker.GetRollingTakenDps();
        CurrentSystem = _activeTracker.CurrentSystem;
    }

    [RelayCommand]
    private void OpenDotlan()
    {
        if (CurrentSystem == "Unknown") return;
        Process.Start(new ProcessStartInfo(DotlanUrl) { UseShellExecute = true });
    }

    [RelayCommand]
    private void ResetCounters()
    {
        _activeTracker?.Reset();
    }

    [RelayCommand]
    private void ToggleSettings() => SettingsOpen = !SettingsOpen;
}
```

- [ ] **Step 2: Implement MainViewModel.cs**

```csharp
// src/EveLogBrowser/ViewModels/MainViewModel.cs
using EveLogBrowser.Services;

namespace EveLogBrowser.ViewModels;

public class MainViewModel
{
    public TopStripViewModel TopStrip { get; }
    public CombatViewModel Combat { get; }
    public PilotsViewModel Pilots { get; }
    public LogViewModel Log { get; }
    public AlertsViewModel Alerts { get; }
    public SettingsViewModel Settings => App.Settings;

    public MainViewModel()
    {
        TopStrip = new TopStripViewModel(App.Settings);
        Combat   = new CombatViewModel(App.ClientManager);
        Pilots   = new PilotsViewModel(App.ClientManager);
        Log      = new LogViewModel(App.ClientManager);
        Alerts   = new AlertsViewModel(App.NotificationService);
    }
}
```

- [ ] **Step 3: Create TopStripView.xaml**

```xml
<!-- src/EveLogBrowser/Views/TopStripView.xaml -->
<UserControl x:Class="EveLogBrowser.Views.TopStripView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             Height="40">
    <Border Background="{StaticResource BrushPanel}"
            BorderBrush="{StaticResource BrushBorder}" BorderThickness="0,0,0,1"
            Padding="8,0">
        <Grid>
            <Grid.ColumnDefinitions>
                <ColumnDefinition Width="Auto"/>
                <ColumnDefinition Width="Auto"/>
                <ColumnDefinition Width="*"/>
                <ColumnDefinition Width="Auto"/>
                <ColumnDefinition Width="Auto"/>
                <ColumnDefinition Width="Auto"/>
            </Grid.ColumnDefinitions>

            <!-- Character dropdown -->
            <ComboBox Grid.Column="0" Width="160" Margin="0,0,8,0"
                      ItemsSource="{Binding Characters}"
                      SelectedItem="{Binding SelectedCharacter}"
                      VerticalAlignment="Center"/>

            <!-- System hyperlink -->
            <Button Grid.Column="1" Style="{StaticResource IconButton}"
                    Command="{Binding OpenDotlanCommand}" Margin="0,0,12,0">
                <StackPanel Orientation="Horizontal">
                    <TextBlock Text="⬡ " Foreground="{StaticResource BrushAccent}"/>
                    <TextBlock Text="{Binding CurrentSystem}" Foreground="{StaticResource BrushAccent}"/>
                    <TextBlock Text=" ↗" Foreground="{StaticResource BrushAccent}" FontSize="9" VerticalAlignment="Top"/>
                </StackPanel>
            </Button>

            <!-- Spacer -->
            <Grid Grid.Column="2"/>

            <!-- DPS readout -->
            <StackPanel Grid.Column="3" Orientation="Horizontal" Margin="0,0,12,0" VerticalAlignment="Center">
                <TextBlock Text="DPS " Foreground="{StaticResource BrushText}"/>
                <TextBlock Text="{Binding DealtDps}" Foreground="{StaticResource BrushDealt}" MinWidth="40"/>
                <TextBlock Text=" / " Foreground="{StaticResource BrushText}"/>
                <TextBlock Text="{Binding TakenDps}" Foreground="{StaticResource BrushTaken}" MinWidth="40"/>
            </StackPanel>

            <!-- Reset button -->
            <Button Grid.Column="4" Style="{StaticResource IconButton}"
                    Command="{Binding ResetCountersCommand}" Margin="0,0,6,0"
                    ToolTip="Reset damage counters">
                <TextBlock Text="↺ Reset"/>
            </Button>

            <!-- Gear / settings -->
            <Button Grid.Column="5" Style="{StaticResource IconButton}"
                    Command="{Binding ToggleSettingsCommand}" ToolTip="Settings">
                <TextBlock Text="⚙"/>
            </Button>
        </Grid>
    </Border>
</UserControl>
```

- [ ] **Step 4: Create SettingsPanel.xaml**

```xml
<!-- src/EveLogBrowser/Views/SettingsPanel.xaml -->
<UserControl x:Class="EveLogBrowser.Views.SettingsPanel"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             Width="260">
    <Border Style="{StaticResource PanelBorder}" Background="{StaticResource BrushPanel}">
        <StackPanel Margin="8">
            <TextBlock Text="SETTINGS" FontWeight="Bold" Foreground="{StaticResource BrushAccent}" Margin="0,0,0,12"/>

            <!-- Auto-reset toggle -->
            <DockPanel Margin="0,0,0,10">
                <TextBlock Text="Auto-reset on new login" DockPanel.Dock="Left" VerticalAlignment="Center"/>
                <CheckBox DockPanel.Dock="Right" IsChecked="{Binding AutoResetOnNewLogin}"
                          HorizontalAlignment="Right"/>
            </DockPanel>

            <!-- Toast toggle -->
            <DockPanel Margin="0,0,0,10">
                <TextBlock Text="Toast notifications" DockPanel.Dock="Left" VerticalAlignment="Center"/>
                <CheckBox DockPanel.Dock="Right" IsChecked="{Binding ShowToastNotifications}"
                          HorizontalAlignment="Right"/>
            </DockPanel>

            <!-- Toast duration -->
            <TextBlock Text="{Binding ToastDurationSeconds, StringFormat='Toast duration: {0}s'}"
                       Margin="0,0,0,4"
                       IsEnabled="{Binding ShowToastNotifications}"/>
            <Slider Minimum="2" Maximum="10" TickFrequency="1" IsSnapToTickEnabled="True"
                    Value="{Binding ToastDurationSeconds}"
                    IsEnabled="{Binding ShowToastNotifications}"
                    Margin="0,0,0,16"/>

            <!-- Save button -->
            <Button Style="{StaticResource IconButton}" Content="Save settings" HorizontalAlignment="Stretch"
                    Click="SaveButton_Click"/>
        </StackPanel>
    </Border>
</UserControl>
```

- [ ] **Step 5: Create SettingsPanel.xaml.cs**

```csharp
// src/EveLogBrowser/Views/SettingsPanel.xaml.cs
using System.Windows.Controls;

namespace EveLogBrowser.Views;

public partial class SettingsPanel : UserControl
{
    public SettingsPanel() => InitializeComponent();

    private void SaveButton_Click(object sender, System.Windows.RoutedEventArgs e)
        => App.Settings.Save();
}
```

- [ ] **Step 6: Verify build**

```powershell
dotnet build EveLogBrowser.sln
```

- [ ] **Step 7: Commit**

```powershell
git add src/EveLogBrowser/ViewModels/ src/EveLogBrowser/Views/TopStripView.xaml src/EveLogBrowser/Views/TopStripView.xaml.cs src/EveLogBrowser/Views/SettingsPanel.xaml src/EveLogBrowser/Views/SettingsPanel.xaml.cs
git commit -m "feat: top strip, settings panel, and main ViewModel wiring"
```

---

## Task 11: Toast Overlay

**Files:**
- Create: `src/EveLogBrowser/Controls/ToastHost.xaml` + `.cs`
- Create: `src/EveLogBrowser/ViewModels/AlertsViewModel.cs` (partial — toast-raising part)

- [ ] **Step 1: Create ToastHost.xaml**

```xml
<!-- src/EveLogBrowser/Controls/ToastHost.xaml -->
<UserControl x:Class="EveLogBrowser.Controls.ToastHost"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             IsHitTestVisible="False">
    <ItemsControl ItemsSource="{Binding Toasts}" HorizontalAlignment="Right" VerticalAlignment="Bottom"
                  Margin="0,0,12,12">
        <ItemsControl.ItemTemplate>
            <DataTemplate>
                <Border Background="#dd1a2233" BorderBrush="{StaticResource BrushAccent}"
                        BorderThickness="1" CornerRadius="4" Padding="10,6" Margin="0,4,0,0" MaxWidth="320">
                    <StackPanel>
                        <TextBlock Text="{Binding Timestamp, StringFormat='HH:mm:ss'}"
                                   Foreground="{StaticResource BrushAccent}" FontSize="9"/>
                        <TextBlock Text="{Binding Message}" Foreground="{StaticResource BrushText}"
                                   TextWrapping="Wrap"/>
                    </StackPanel>
                </Border>
            </DataTemplate>
        </ItemsControl.ItemTemplate>
    </ItemsControl>
</UserControl>
```

- [ ] **Step 2: Create ToastHost.xaml.cs**

```csharp
// src/EveLogBrowser/Controls/ToastHost.xaml.cs
using System.Collections.ObjectModel;
using System.Windows.Controls;
using System.Windows.Threading;
using EveLogBrowser.Models;

namespace EveLogBrowser.Controls;

public partial class ToastHost : UserControl
{
    public ObservableCollection<NotificationLine> Toasts { get; } = new();
    private const int MaxToasts = 3;

    public ToastHost()
    {
        InitializeComponent();
        DataContext = this;
    }

    public void Show(NotificationLine notification, int durationSeconds)
    {
        if (!App.Settings.ShowToastNotifications) return;

        while (Toasts.Count >= MaxToasts)
            Toasts.RemoveAt(0);

        Toasts.Add(notification);

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(durationSeconds) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            Toasts.Remove(notification);
        };
        timer.Start();
    }
}
```

- [ ] **Step 3: Create AlertsViewModel.cs**

```csharp
// src/EveLogBrowser/ViewModels/AlertsViewModel.cs
using System.Collections.ObjectModel;
using System.Windows;
using EveLogBrowser.Models;
using EveLogBrowser.Services;

namespace EveLogBrowser.ViewModels;

public class AlertsViewModel
{
    public ObservableCollection<NotificationLine> Alerts { get; } = new();

    public event EventHandler<NotificationLine>? ToastRequested;

    public AlertsViewModel(NotificationService notificationService)
    {
        notificationService.AlertRaised += (_, notification) =>
        {
            Application.Current.Dispatcher.InvokeAsync(() =>
            {
                Alerts.Insert(0, notification);
                ToastRequested?.Invoke(this, notification);
            });
        };
    }
}
```

- [ ] **Step 4: Verify build**

```powershell
dotnet build EveLogBrowser.sln
```

- [ ] **Step 5: Commit**

```powershell
git add src/EveLogBrowser/Controls/ src/EveLogBrowser/ViewModels/AlertsViewModel.cs
git commit -m "feat: toast overlay and alerts view model"
```

---

## Task 12: DamageBreakdownBar Custom Control

**Files:**
- Create: `src/EveLogBrowser/Controls/DamageBreakdownBar.xaml` + `.cs`

This reusable control renders a stacked EM/Thermal/Kinetic/Explosive bar + percentage labels. It is used in both the Combat tab and the Pilots tab.

- [ ] **Step 1: Create DamageBreakdownBar.xaml**

```xml
<!-- src/EveLogBrowser/Controls/DamageBreakdownBar.xaml -->
<UserControl x:Class="EveLogBrowser.Controls.DamageBreakdownBar"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             x:Name="Root">
    <StackPanel>
        <!-- Stacked bar -->
        <Grid Height="8">
            <Grid.ColumnDefinitions>
                <ColumnDefinition Width="{Binding EMProportion, ElementName=Root}"/>
                <ColumnDefinition Width="{Binding ThermalProportion, ElementName=Root}"/>
                <ColumnDefinition Width="{Binding KineticProportion, ElementName=Root}"/>
                <ColumnDefinition Width="{Binding ExplosiveProportion, ElementName=Root}"/>
            </Grid.ColumnDefinitions>
            <Rectangle Grid.Column="0" Fill="{StaticResource BrushEM}"/>
            <Rectangle Grid.Column="1" Fill="{StaticResource BrushThermal}"/>
            <Rectangle Grid.Column="2" Fill="{StaticResource BrushKinetic}"/>
            <Rectangle Grid.Column="3" Fill="{StaticResource BrushExplosive}"/>
        </Grid>
        <!-- Labels -->
        <StackPanel Orientation="Horizontal" Margin="0,2,0,0">
            <TextBlock Text="{Binding EMLabel,     ElementName=Root}" Foreground="{StaticResource BrushEM}"      FontSize="9" Margin="0,0,6,0"/>
            <TextBlock Text="{Binding ThermalLabel, ElementName=Root}" Foreground="{StaticResource BrushThermal}" FontSize="9" Margin="0,0,6,0"/>
            <TextBlock Text="{Binding KineticLabel, ElementName=Root}" Foreground="{StaticResource BrushKinetic}" FontSize="9" Margin="0,0,6,0"/>
            <TextBlock Text="{Binding ExplosiveLabel,ElementName=Root}" Foreground="{StaticResource BrushExplosive}" FontSize="9"/>
        </StackPanel>
    </StackPanel>
</UserControl>
```

- [ ] **Step 2: Create DamageBreakdownBar.xaml.cs**

The input values (EM, Thermal, Kinetic, Explosive) are `DependencyProperty` so they can be bound from outside.
The computed proportions and labels are also `DependencyProperty` (read-only, updated in the changed callback) so WPF column bindings update correctly.

```csharp
// src/EveLogBrowser/Controls/DamageBreakdownBar.xaml.cs
using System.Windows;
using System.Windows.Controls;

namespace EveLogBrowser.Controls;

public partial class DamageBreakdownBar : UserControl
{
    // Input DependencyProperties
    public static readonly DependencyProperty EMProperty =
        DependencyProperty.Register(nameof(EM), typeof(int), typeof(DamageBreakdownBar),
            new PropertyMetadata(0, OnValuesChanged));
    public static readonly DependencyProperty ThermalProperty =
        DependencyProperty.Register(nameof(Thermal), typeof(int), typeof(DamageBreakdownBar),
            new PropertyMetadata(0, OnValuesChanged));
    public static readonly DependencyProperty KineticProperty =
        DependencyProperty.Register(nameof(Kinetic), typeof(int), typeof(DamageBreakdownBar),
            new PropertyMetadata(0, OnValuesChanged));
    public static readonly DependencyProperty ExplosiveProperty =
        DependencyProperty.Register(nameof(Explosive), typeof(int), typeof(DamageBreakdownBar),
            new PropertyMetadata(0, OnValuesChanged));

    // Computed output DependencyProperties (so column width bindings update)
    public static readonly DependencyProperty EMProportionProperty =
        DependencyProperty.Register(nameof(EMProportion), typeof(GridLength), typeof(DamageBreakdownBar),
            new PropertyMetadata(new GridLength(1, GridUnitType.Star)));
    public static readonly DependencyProperty ThermalProportionProperty =
        DependencyProperty.Register(nameof(ThermalProportion), typeof(GridLength), typeof(DamageBreakdownBar),
            new PropertyMetadata(new GridLength(1, GridUnitType.Star)));
    public static readonly DependencyProperty KineticProportionProperty =
        DependencyProperty.Register(nameof(KineticProportion), typeof(GridLength), typeof(DamageBreakdownBar),
            new PropertyMetadata(new GridLength(1, GridUnitType.Star)));
    public static readonly DependencyProperty ExplosiveProportionProperty =
        DependencyProperty.Register(nameof(ExplosiveProportion), typeof(GridLength), typeof(DamageBreakdownBar),
            new PropertyMetadata(new GridLength(1, GridUnitType.Star)));
    public static readonly DependencyProperty EMLabelProperty =
        DependencyProperty.Register(nameof(EMLabel), typeof(string), typeof(DamageBreakdownBar), new PropertyMetadata(""));
    public static readonly DependencyProperty ThermalLabelProperty =
        DependencyProperty.Register(nameof(ThermalLabel), typeof(string), typeof(DamageBreakdownBar), new PropertyMetadata(""));
    public static readonly DependencyProperty KineticLabelProperty =
        DependencyProperty.Register(nameof(KineticLabel), typeof(string), typeof(DamageBreakdownBar), new PropertyMetadata(""));
    public static readonly DependencyProperty ExplosiveLabelProperty =
        DependencyProperty.Register(nameof(ExplosiveLabel), typeof(string), typeof(DamageBreakdownBar), new PropertyMetadata(""));

    public int EM        { get => (int)GetValue(EMProperty);        set => SetValue(EMProperty, value); }
    public int Thermal   { get => (int)GetValue(ThermalProperty);   set => SetValue(ThermalProperty, value); }
    public int Kinetic   { get => (int)GetValue(KineticProperty);   set => SetValue(KineticProperty, value); }
    public int Explosive { get => (int)GetValue(ExplosiveProperty); set => SetValue(ExplosiveProperty, value); }

    public GridLength EMProportion        { get => (GridLength)GetValue(EMProportionProperty);        private set => SetValue(EMProportionProperty, value); }
    public GridLength ThermalProportion   { get => (GridLength)GetValue(ThermalProportionProperty);   private set => SetValue(ThermalProportionProperty, value); }
    public GridLength KineticProportion   { get => (GridLength)GetValue(KineticProportionProperty);   private set => SetValue(KineticProportionProperty, value); }
    public GridLength ExplosiveProportion { get => (GridLength)GetValue(ExplosiveProportionProperty); private set => SetValue(ExplosiveProportionProperty, value); }
    public string EMLabel        { get => (string)GetValue(EMLabelProperty);        private set => SetValue(EMLabelProperty, value); }
    public string ThermalLabel   { get => (string)GetValue(ThermalLabelProperty);   private set => SetValue(ThermalLabelProperty, value); }
    public string KineticLabel   { get => (string)GetValue(KineticLabelProperty);   private set => SetValue(KineticLabelProperty, value); }
    public string ExplosiveLabel { get => (string)GetValue(ExplosiveLabelProperty); private set => SetValue(ExplosiveLabelProperty, value); }

    public DamageBreakdownBar() => InitializeComponent();

    private static void OnValuesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((DamageBreakdownBar)d).Recalculate();

    private void Recalculate()
    {
        var total = EM + Thermal + Kinetic + Explosive;
        if (total == 0)
        {
            EMProportion = ThermalProportion = KineticProportion = ExplosiveProportion
                = new GridLength(1, GridUnitType.Star);
            EMLabel = ThermalLabel = KineticLabel = ExplosiveLabel = "";
            return;
        }
        EMProportion        = new GridLength(EM,        GridUnitType.Star);
        ThermalProportion   = new GridLength(Thermal,   GridUnitType.Star);
        KineticProportion   = new GridLength(Kinetic,   GridUnitType.Star);
        ExplosiveProportion = new GridLength(Explosive, GridUnitType.Star);
        EMLabel        = $"EM {EM * 100 / total}%";
        ThermalLabel   = $"Th {Thermal * 100 / total}%";
        KineticLabel   = $"Ki {Kinetic * 100 / total}%";
        ExplosiveLabel = $"Ex {Explosive * 100 / total}%";
    }
}
```

- [ ] **Step 3: Verify build**

```powershell
dotnet build EveLogBrowser.sln
```

- [ ] **Step 4: Commit**

```powershell
git add src/EveLogBrowser/Controls/DamageBreakdownBar.xaml src/EveLogBrowser/Controls/DamageBreakdownBar.xaml.cs
git commit -m "feat: DamageBreakdownBar reusable stacked-color control"
```

---

## Task 13: CombatView + CombatViewModel (LiveCharts2)

**Files:**
- Create: `src/EveLogBrowser/ViewModels/CombatViewModel.cs`
- Create: `src/EveLogBrowser/Views/CombatView.xaml` + `.cs`

The chart uses 8 `LineSeries<DateTimePoint?>` (4 damage types × 2 directions). Each series only has a non-null value at time points where damage of that type occurred — null gaps produce a natural color-switching line effect.

- [ ] **Step 1: Implement CombatViewModel.cs**

```csharp
// src/EveLogBrowser/ViewModels/CombatViewModel.cs
using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using EveLogBrowser.Models;
using EveLogBrowser.Services;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace EveLogBrowser.ViewModels;

public partial class CombatViewModel : ObservableObject
{
    private CombatTracker? _tracker;

    // Dealt series — one per damage type
    private readonly ObservableCollection<DateTimePoint?> _dealtEM      = new();
    private readonly ObservableCollection<DateTimePoint?> _dealtThermal = new();
    private readonly ObservableCollection<DateTimePoint?> _dealtKinetic = new();
    private readonly ObservableCollection<DateTimePoint?> _dealtExpl    = new();

    // Taken series
    private readonly ObservableCollection<DateTimePoint?> _takenEM      = new();
    private readonly ObservableCollection<DateTimePoint?> _takenThermal = new();
    private readonly ObservableCollection<DateTimePoint?> _takenKinetic = new();
    private readonly ObservableCollection<DateTimePoint?> _takenExpl    = new();

    public ISeries[] Series { get; }

    [ObservableProperty] private int _totalDealt;
    [ObservableProperty] private int _totalTaken;
    [ObservableProperty] private int _dealtEM_Total;
    [ObservableProperty] private int _dealtThermal_Total;
    [ObservableProperty] private int _dealtKinetic_Total;
    [ObservableProperty] private int _dealtExplosive_Total;
    [ObservableProperty] private int _takenEM_Total;
    [ObservableProperty] private int _takenThermal_Total;
    [ObservableProperty] private int _takenKinetic_Total;
    [ObservableProperty] private int _takenExplosive_Total;

    public CombatViewModel(ClientManager clientManager)
    {
        Series = BuildSeries();
        clientManager.ClientAdded += (_, tracker) =>
        {
            _tracker = tracker;
            // Events fire on background thread — dispatch to UI thread before touching collections
            tracker.DealtHit += (_, point) => Application.Current.Dispatcher.InvokeAsync(() => OnNewDealtPoint(point));
            tracker.TakenHit += (_, point) => Application.Current.Dispatcher.InvokeAsync(() => OnNewTakenPoint(point));
            tracker.SessionReset += (_, _) => Application.Current.Dispatcher.InvokeAsync(ClearAll);
        };
    }

    // Called on UI thread (already dispatched by the subscriber above)
    private void OnNewDealtPoint(DamageChartPoint p)
    {
        AppendToType(p, _dealtEM, _dealtThermal, _dealtKinetic, _dealtExpl);
        if (_tracker == null) return;
        TotalDealt           = _tracker.GetTotalDealt();
        DealtEM_Total        = _tracker.GetTotalDealtByType(DamageType.EM);
        DealtThermal_Total   = _tracker.GetTotalDealtByType(DamageType.Thermal);
        DealtKinetic_Total   = _tracker.GetTotalDealtByType(DamageType.Kinetic);
        DealtExplosive_Total = _tracker.GetTotalDealtByType(DamageType.Explosive);
    }

    private void OnNewTakenPoint(DamageChartPoint p)
    {
        AppendToType(p, _takenEM, _takenThermal, _takenKinetic, _takenExpl);
        if (_tracker == null) return;
        TotalTaken           = _tracker.GetTotalTaken();
        TakenEM_Total        = _tracker.GetTotalTakenByType(DamageType.EM);
        TakenThermal_Total   = _tracker.GetTotalTakenByType(DamageType.Thermal);
        TakenKinetic_Total   = _tracker.GetTotalTakenByType(DamageType.Kinetic);
        TakenExplosive_Total = _tracker.GetTotalTakenByType(DamageType.Explosive);
    }

    private static void AppendToType(
        DamageChartPoint p,
        ObservableCollection<DateTimePoint?> em,
        ObservableCollection<DateTimePoint?> thermal,
        ObservableCollection<DateTimePoint?> kinetic,
        ObservableCollection<DateTimePoint?> expl)
    {
        var pt = new DateTimePoint(p.Timestamp, p.Amount);
        em.Add     (p.Type == DamageType.EM       ? pt : null);
        thermal.Add(p.Type == DamageType.Thermal  ? pt : null);
        kinetic.Add(p.Type == DamageType.Kinetic  ? pt : null);
        expl.Add   (p.Type == DamageType.Explosive ? pt : null);
    }

    private void ClearAll()
    {
        _dealtEM.Clear(); _dealtThermal.Clear(); _dealtKinetic.Clear(); _dealtExpl.Clear();
        _takenEM.Clear(); _takenThermal.Clear(); _takenKinetic.Clear(); _takenExpl.Clear();
        TotalDealt = TotalTaken = 0;
    }

    private ISeries[] BuildSeries()
    {
        static LineSeries<DateTimePoint?> MakeSeries(
            string name,
            ObservableCollection<DateTimePoint?> values,
            SKColor color) => new()
        {
            Name = name,
            Values = values,
            Stroke = new SolidColorPaint(color) { StrokeThickness = 2.5f },
            Fill = new SolidColorPaint(color.WithAlpha(20)),
            GeometrySize = 0,
            LineSmoothness = 0.3
        };

        return
        [
            MakeSeries("Dealt EM",       _dealtEM,      new SKColor(0x3a, 0x7b, 0xd5)),
            MakeSeries("Dealt Thermal",  _dealtThermal, new SKColor(0xcc, 0x33, 0x33)),
            MakeSeries("Dealt Kinetic",  _dealtKinetic, new SKColor(0x88, 0x88, 0x88)),
            MakeSeries("Dealt Expl",     _dealtExpl,    new SKColor(0xd4, 0xa0, 0x17)),
            MakeSeries("Taken EM",       _takenEM,      new SKColor(0x3a, 0x7b, 0xd5)),
            MakeSeries("Taken Thermal",  _takenThermal, new SKColor(0xcc, 0x33, 0x33)),
            MakeSeries("Taken Kinetic",  _takenKinetic, new SKColor(0x88, 0x88, 0x88)),
            MakeSeries("Taken Expl",     _takenExpl,    new SKColor(0xd4, 0xa0, 0x17)),
        ];
    }
}
```

- [ ] **Step 2: Create CombatView.xaml**

```xml
<!-- src/EveLogBrowser/Views/CombatView.xaml -->
<UserControl x:Class="EveLogBrowser.Views.CombatView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:lvc="clr-namespace:LiveChartsCore.SkiaSharpView.WPF;assembly=LiveChartsCore.SkiaSharpView.WPF"
             xmlns:ctrl="clr-namespace:EveLogBrowser.Controls">
    <Grid Margin="8">
        <Grid.RowDefinitions>
            <RowDefinition Height="*"/>
            <RowDefinition Height="Auto"/>
            <RowDefinition Height="Auto"/>
        </Grid.RowDefinitions>

        <!-- DPS Chart -->
        <Border Grid.Row="0" Style="{StaticResource PanelBorder}">
            <lvc:CartesianChart Series="{Binding Series}"
                                AnimationsSpeed="00:00:00.150"
                                Background="Transparent">
                <lvc:CartesianChart.XAxes>
                    <lvc:Axis LabelsPaint="{x:Null}" SeparatorsPaint="{x:Null}"/>
                </lvc:CartesianChart.XAxes>
                <lvc:CartesianChart.YAxes>
                    <lvc:Axis LabelsPaint="{x:Null}" SeparatorsPaint="{x:Null}"/>
                </lvc:CartesianChart.YAxes>
            </lvc:CartesianChart>
        </Border>

        <!-- DEALT breakdown bar -->
        <Border Grid.Row="1" Style="{StaticResource PanelBorder}" Margin="0,6,0,0">
            <DockPanel>
                <TextBlock DockPanel.Dock="Left" Text="DEALT" Foreground="{StaticResource BrushDealt}"
                           FontWeight="Bold" Width="48" VerticalAlignment="Center"/>
                <TextBlock DockPanel.Dock="Right" VerticalAlignment="Center" Margin="8,0,0,0"
                           Foreground="{StaticResource BrushText}">
                    <Run Text="{Binding TotalDealt}"/>
                    <Run Text=" dmg"/>
                </TextBlock>
                <ctrl:DamageBreakdownBar EM="{Binding DealtEM_Total}" Thermal="{Binding DealtThermal_Total}"
                                         Kinetic="{Binding DealtKinetic_Total}" Explosive="{Binding DealtExplosive_Total}"/>
            </DockPanel>
        </Border>

        <!-- TAKEN breakdown bar -->
        <Border Grid.Row="2" Style="{StaticResource PanelBorder}" Margin="0,4,0,0">
            <DockPanel>
                <TextBlock DockPanel.Dock="Left" Text="TAKEN" Foreground="{StaticResource BrushTaken}"
                           FontWeight="Bold" Width="48" VerticalAlignment="Center"/>
                <TextBlock DockPanel.Dock="Right" VerticalAlignment="Center" Margin="8,0,0,0"
                           Foreground="{StaticResource BrushText}">
                    <Run Text="{Binding TotalTaken}"/>
                    <Run Text=" dmg"/>
                </TextBlock>
                <ctrl:DamageBreakdownBar EM="{Binding TakenEM_Total}" Thermal="{Binding TakenThermal_Total}"
                                         Kinetic="{Binding TakenKinetic_Total}" Explosive="{Binding TakenExplosive_Total}"/>
            </DockPanel>
        </Border>
    </Grid>
</UserControl>
```

- [ ] **Step 3: Create CombatView.xaml.cs**

```csharp
// src/EveLogBrowser/Views/CombatView.xaml.cs
using System.Windows.Controls;
namespace EveLogBrowser.Views;
public partial class CombatView : UserControl { public CombatView() => InitializeComponent(); }
```

- [ ] **Step 4: Verify build**

```powershell
dotnet build EveLogBrowser.sln
```

- [ ] **Step 5: Commit**

```powershell
git add src/EveLogBrowser/ViewModels/CombatViewModel.cs src/EveLogBrowser/Views/CombatView.xaml src/EveLogBrowser/Views/CombatView.xaml.cs
git commit -m "feat: CombatView with LiveCharts2 color-segmented DPS lines"
```

---

## Task 14: PilotsView + LogView + AlertsView

**Files:**
- Create: `src/EveLogBrowser/ViewModels/PilotsViewModel.cs`
- Create: `src/EveLogBrowser/ViewModels/LogViewModel.cs`
- Create: `src/EveLogBrowser/Views/PilotsView.xaml` + `.cs`
- Create: `src/EveLogBrowser/Views/LogView.xaml` + `.cs`
- Create: `src/EveLogBrowser/Views/AlertsView.xaml` + `.cs`

- [ ] **Step 1: Implement PilotsViewModel.cs**

```csharp
// src/EveLogBrowser/ViewModels/PilotsViewModel.cs
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using CommunityToolkit.Mvvm.Input;
using EveLogBrowser.Models;
using EveLogBrowser.Services;

namespace EveLogBrowser.ViewModels;

public partial class PilotsViewModel
{
    public ObservableCollection<AttackerRecord> Attackers { get; } = new();

    private CombatTracker? _tracker;

    public PilotsViewModel(ClientManager clientManager)
    {
        clientManager.ClientAdded += (_, tracker) =>
        {
            _tracker = tracker;
            // TakenHit fires on background thread — RefreshList dispatches to UI thread internally
            tracker.TakenHit += (_, _) => RefreshList();
            tracker.SessionReset += (_, _) =>
                Application.Current.Dispatcher.InvokeAsync(Attackers.Clear);
        };
    }

    private void RefreshList()
    {
        if (_tracker == null) return;
        Application.Current.Dispatcher.InvokeAsync(() =>
        {
            Attackers.Clear();
            foreach (var a in _tracker.GetAttackersSortedByDamage())
                Attackers.Add(a);
        });
    }

    [RelayCommand]
    private void OpenZKillboard(string name)
    {
        var url = $"https://zkillboard.com/search/{Uri.EscapeDataString(name)}/";
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    }
}
```

- [ ] **Step 2: Implement LogViewModel.cs**

```csharp
// src/EveLogBrowser/ViewModels/LogViewModel.cs
using System.Collections.ObjectModel;
using System.Windows;
using EveLogBrowser.Services;

namespace EveLogBrowser.ViewModels;

public class LogViewModel
{
    public ObservableCollection<string> Lines { get; } = new();

    public LogViewModel(ClientManager clientManager)
    {
        clientManager.ClientAdded += (_, tracker) =>
        {
            // Wire through the watcher — subscribe to raw lines via ClientManager event
        };

        // Listen to raw lines via the App-level ClientManager
        App.ClientManager.ClientAdded += (_, _) => { };
    }

    public void AppendLine(string line)
    {
        Application.Current.Dispatcher.InvokeAsync(() =>
        {
            Lines.Add(line);
            // Keep last 2000 lines to prevent unbounded growth
            while (Lines.Count > 2000) Lines.RemoveAt(0);
        });
    }
}
```

- [ ] **Step 3: Create PilotsView.xaml**

```xml
<!-- src/EveLogBrowser/Views/PilotsView.xaml -->
<UserControl x:Class="EveLogBrowser.Views.PilotsView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:ctrl="clr-namespace:EveLogBrowser.Controls">
    <Border Style="{StaticResource PanelBorder}" Margin="8">
        <ScrollViewer VerticalScrollBarVisibility="Auto">
            <ItemsControl ItemsSource="{Binding Attackers}">
                <ItemsControl.ItemTemplate>
                    <DataTemplate>
                        <Border BorderBrush="{StaticResource BrushBorder}" BorderThickness="0,0,0,1"
                                Padding="4,6">
                            <Grid>
                                <Grid.ColumnDefinitions>
                                    <ColumnDefinition Width="*"/>
                                    <ColumnDefinition Width="160"/>
                                    <ColumnDefinition Width="70"/>
                                    <ColumnDefinition Width="24"/>
                                </Grid.ColumnDefinitions>
                                <TextBlock Grid.Column="0" Text="{Binding Name}"
                                           Foreground="{StaticResource BrushText}" VerticalAlignment="Center"/>
                                <ctrl:DamageBreakdownBar Grid.Column="1"
                                    EM="{Binding EMDamage}" Thermal="{Binding ThermalDamage}"
                                    Kinetic="{Binding KineticDamage}" Explosive="{Binding ExplosiveDamage}"
                                    VerticalAlignment="Center"/>
                                <TextBlock Grid.Column="2" Text="{Binding TotalDamage}"
                                           Foreground="{StaticResource BrushTaken}"
                                           HorizontalAlignment="Right" VerticalAlignment="Center" Margin="4,0"/>
                                <Button Grid.Column="3" Style="{StaticResource IconButton}"
                                        Command="{Binding DataContext.OpenZKillboardCommand,
                                                  RelativeSource={RelativeSource AncestorType=ItemsControl}}"
                                        CommandParameter="{Binding Name}"
                                        ToolTip="Search on zKillboard">
                                    <TextBlock Text="↗" FontSize="10"/>
                                </Button>
                            </Grid>
                        </Border>
                    </DataTemplate>
                </ItemsControl.ItemTemplate>
            </ItemsControl>
        </ScrollViewer>
    </Border>
</UserControl>
```

- [ ] **Step 4: Create LogView.xaml**

```xml
<!-- src/EveLogBrowser/Views/LogView.xaml -->
<UserControl x:Class="EveLogBrowser.Views.LogView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             x:Name="Root">
    <Border Style="{StaticResource PanelBorder}" Margin="8">
        <ScrollViewer x:Name="Scroller" VerticalScrollBarVisibility="Auto"
                      ScrollChanged="Scroller_ScrollChanged">
            <ItemsControl ItemsSource="{Binding Lines}">
                <ItemsControl.ItemTemplate>
                    <DataTemplate>
                        <TextBlock Text="{Binding}" FontFamily="Consolas" FontSize="11"
                                   Foreground="{StaticResource BrushText}" TextWrapping="NoWrap"/>
                    </DataTemplate>
                </ItemsControl.ItemTemplate>
            </ItemsControl>
        </ScrollViewer>
    </Border>
</UserControl>
```

- [ ] **Step 5: Create LogView.xaml.cs** (scroll-lock logic)

```csharp
// src/EveLogBrowser/Views/LogView.xaml.cs
using System.Windows.Controls;

namespace EveLogBrowser.Views;

public partial class LogView : UserControl
{
    private bool _autoScroll = true;

    public LogView() => InitializeComponent();

    private void Scroller_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (e.ExtentHeightChange == 0)
        {
            // User scrolled — check if at bottom
            _autoScroll = Scroller.VerticalOffset >= Scroller.ScrollableHeight - 2;
        }
        else if (_autoScroll)
        {
            Scroller.ScrollToEnd();
        }
    }
}
```

- [ ] **Step 6: Create AlertsView.xaml**

```xml
<!-- src/EveLogBrowser/Views/AlertsView.xaml -->
<UserControl x:Class="EveLogBrowser.Views.AlertsView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <Border Style="{StaticResource PanelBorder}" Margin="8">
        <ScrollViewer VerticalScrollBarVisibility="Auto">
            <ItemsControl ItemsSource="{Binding Alerts}">
                <ItemsControl.ItemTemplate>
                    <DataTemplate>
                        <Border BorderBrush="{StaticResource BrushBorder}" BorderThickness="0,0,0,1"
                                Padding="4,5">
                            <StackPanel Orientation="Horizontal">
                                <TextBlock Text="{Binding Timestamp, StringFormat='HH:mm:ss'}"
                                           Foreground="{StaticResource BrushAccent}"
                                           FontFamily="Consolas" Margin="0,0,10,0"/>
                                <TextBlock Text="{Binding Message}"
                                           Foreground="{StaticResource BrushText}"
                                           TextWrapping="Wrap"/>
                            </StackPanel>
                        </Border>
                    </DataTemplate>
                </ItemsControl.ItemTemplate>
            </ItemsControl>
        </ScrollViewer>
    </Border>
</UserControl>
```

- [ ] **Step 7: Create code-behind stubs for views that need them**

```csharp
// src/EveLogBrowser/Views/PilotsView.xaml.cs
using System.Windows.Controls;
namespace EveLogBrowser.Views;
public partial class PilotsView : UserControl { public PilotsView() => InitializeComponent(); }
```

```csharp
// src/EveLogBrowser/Views/AlertsView.xaml.cs
using System.Windows.Controls;
namespace EveLogBrowser.Views;
public partial class AlertsView : UserControl { public AlertsView() => InitializeComponent(); }
```

- [ ] **Step 8: Verify build**

```powershell
dotnet build EveLogBrowser.sln
```

- [ ] **Step 9: Commit**

```powershell
git add src/EveLogBrowser/ViewModels/PilotsViewModel.cs src/EveLogBrowser/ViewModels/LogViewModel.cs src/EveLogBrowser/Views/
git commit -m "feat: Pilots, Log, and Alerts views with ViewModels"
```

---

## Task 15: MainWindow — Tabs, Settings Flyout, Toast Host, Log Directory Banner

**Files:**
- Modify: `src/EveLogBrowser/Views/MainWindow.xaml`
- Modify: `src/EveLogBrowser/Views/MainWindow.xaml.cs`

- [ ] **Step 1: Replace MainWindow.xaml**

```xml
<!-- src/EveLogBrowser/Views/MainWindow.xaml -->
<Window x:Class="EveLogBrowser.Views.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:views="clr-namespace:EveLogBrowser.Views"
        xmlns:ctrl="clr-namespace:EveLogBrowser.Controls"
        Title="EVE Log Browser" Height="700" Width="1100" MinHeight="500" MinWidth="700">
    <Grid>
        <Grid.RowDefinitions>
            <RowDefinition Height="Auto"/>  <!-- warning banner -->
            <RowDefinition Height="40"/>    <!-- top strip -->
            <RowDefinition Height="*"/>     <!-- tab content -->
        </Grid.RowDefinitions>

        <!-- Log directory missing warning -->
        <Border Grid.Row="0" Background="#882a1000"
                Visibility="{Binding TopStrip.LogDirectoryMissing,
                             Converter={StaticResource BoolToVisibility}}"
                Padding="8,4">
            <TextBlock Text="⚠ EVE log folder not found — launch EVE Online to generate logs."
                       Foreground="#ffcc44" FontFamily="Consolas"/>
        </Border>

        <!-- Top strip -->
        <views:TopStripView Grid.Row="1" DataContext="{Binding TopStrip}"/>

        <!-- Main content area with settings flyout overlay -->
        <Grid Grid.Row="2">
            <!-- Tab control -->
            <TabControl>
                <TabItem Header="⚔ Combat">
                    <views:CombatView DataContext="{Binding Combat}"/>
                </TabItem>
                <TabItem Header="👥 Pilots">
                    <views:PilotsView DataContext="{Binding Pilots}"/>
                </TabItem>
                <TabItem Header="📜 Log">
                    <views:LogView DataContext="{Binding Log}"/>
                </TabItem>
                <TabItem Header="🔔 Alerts">
                    <views:AlertsView DataContext="{Binding Alerts}"/>
                </TabItem>
            </TabControl>

            <!-- Settings flyout (slides in from right) -->
            <Border HorizontalAlignment="Right" VerticalAlignment="Stretch"
                    Visibility="{Binding TopStrip.SettingsOpen,
                                 Converter={StaticResource BoolToVisibility}}"
                    Width="270" Background="{StaticResource BrushBackground}"
                    BorderBrush="{StaticResource BrushBorder}" BorderThickness="1,0,0,0"
                    Panel.ZIndex="10">
                <views:SettingsPanel DataContext="{Binding Settings}"/>
            </Border>

            <!-- Toast host (bottom-right overlay, non-interactive) -->
            <ctrl:ToastHost x:Name="ToastHost"
                            HorizontalAlignment="Right" VerticalAlignment="Bottom"
                            Panel.ZIndex="20"/>
        </Grid>
    </Grid>
</Window>
```

- [ ] **Step 2: Replace MainWindow.xaml.cs**

```csharp
// src/EveLogBrowser/Views/MainWindow.xaml.cs
using System.Windows;
using EveLogBrowser.ViewModels;

namespace EveLogBrowser.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        var vm = new MainViewModel();
        DataContext = vm;

        // Wire alerts to toast host
        vm.Alerts.ToastRequested += (_, notification) =>
            ToastHost.Show(notification, App.Settings.ToastDurationSeconds);
    }
}
```

- [ ] **Step 3: Add BoolToVisibility converter to App.xaml**

Add inside the `ResourceDictionary` in `App.xaml` (after the merged theme dictionary):

```xml
<BooleanToVisibilityConverter x:Key="BoolToVisibility"/>
```

- [ ] **Step 4: Wire LogViewModel to receive raw lines from ClientManager**

In `App.xaml.cs`, inside `OnStartup`, after `ClientManager.Start()`:

```csharp
// Patch LogViewModel to receive lines from all watchers
// This is done via App-level event wiring since MainViewModel is created in MainWindow
```

The cleaner approach: update `ClientManager` to expose a `LinesReceived` event at the manager level. Add to `ClientManager.cs`:

```csharp
public event EventHandler<string>? LineReceived;
```

And in `TryAddFile`, inside the `watcher.LinesReceived` handler, after parsing:
```csharp
foreach (var rawLine in lines)
    LineReceived?.Invoke(this, rawLine);
```

Then in `LogViewModel` constructor, replace the stub comment with:
```csharp
App.ClientManager.LineReceived += (_, line) => AppendLine(line);
```

- [ ] **Step 5: Wire NotificationService into ClientManager line processing**

In `ClientManager.TryAddFile`, inside the `watcher.LinesReceived` handler, after `tracker.ProcessLine(parsed)`:
```csharp
App.NotificationService.ProcessLine(parsed);
```

- [ ] **Step 6: Wire auto-reset setting in ClientManager**

In `ClientManager.TryAddFile`, update the `watcher.NewLoginDetected` handler:
```csharp
watcher.NewLoginDetected += (_, _) =>
{
    if (App.Settings.AutoResetOnNewLogin)
        tracker.Reset();
};
```

- [ ] **Step 7: Final build**

```powershell
dotnet build EveLogBrowser.sln
```

Expected: `Build succeeded. 0 Error(s)`

- [ ] **Step 8: Run all tests**

```powershell
dotnet test EveLogBrowser.sln -v minimal
```

Expected: all tests pass

- [ ] **Step 9: Launch and smoke-test**

```powershell
dotnet run --project src/EveLogBrowser/EveLogBrowser.csproj
```

Verify:
- App launches with dark EVE theme
- Warning banner shows if EVE log folder is missing
- Top strip shows character dropdown, system hyperlink, DPS counters, Reset button, gear icon
- All four tabs are accessible
- Settings flyout opens/closes with gear icon
- Toast toggle, duration slider are functional
- If EVE is running: character appears in dropdown, log lines stream in Log tab, combat events appear in Combat tab

- [ ] **Step 10: Commit**

```powershell
git add src/EveLogBrowser/Views/MainWindow.xaml src/EveLogBrowser/Views/MainWindow.xaml.cs src/EveLogBrowser/App.xaml src/EveLogBrowser/App.xaml.cs src/EveLogBrowser/Services/ClientManager.cs
git commit -m "feat: MainWindow with tabs, settings flyout, toast host, and final wiring"
```

---

## Self-Review Checklist (for executor)

After completing all tasks, verify each spec requirement is met:

| Requirement | Task |
|---|---|
| Real-time FileSystemWatcher | Task 5 |
| UTF-16/UTF-8 encoding handling | Task 5 |
| HTML tag stripping | Task 3 |
| Damage dealt / taken tracking | Task 6 |
| 4 damage types with colors | Task 8, 12, 13 |
| Rolling 10s DPS | Task 6 |
| Chart: dealt above, taken below, color-segmented lines | Task 13 |
| Stacked type breakdown bars | Task 12 |
| Current system + Dotlan hyperlink | Task 10 |
| Attacker leaderboard sorted by damage | Task 6, 14 |
| zKillboard search links | Task 14 |
| Raw log stream with scroll-lock | Task 14 |
| 4th Alerts tab | Task 11, 14 |
| Settings flyout (gear icon) | Task 10 |
| Toast notifications toggle + duration | Task 9, 11 |
| Auto-reset on new login (configurable) | Task 9, 15 |
| Manual reset button | Task 10 |
| Multi-client character dropdown | Task 10 |
| Log directory missing warning | Task 15 |
| Settings persisted to disk | Task 9 |
