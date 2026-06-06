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
