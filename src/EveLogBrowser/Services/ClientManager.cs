using System.IO;
using EveLogBrowser.Parsing;

namespace EveLogBrowser.Services;

public sealed class ClientManager : IDisposable
{
    private static readonly string LogDirectory =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "EVE", "logs", "Gamelogs");

    private readonly object _clientsLock = new();
    private readonly Dictionary<string, (CombatTracker tracker, LogWatcher watcher)> _clients = new();
    private readonly System.Timers.Timer _pollTimer;
    private volatile FileSystemWatcher? _dirWatcher;

    public event EventHandler<CombatTracker>? ClientAdded;
    public event EventHandler<string>? LineReceived;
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
            _pollTimer.Start();
            return;
        }

        ScanForNewFiles();
    }

    private void WatchDirectory()
    {
        if (_dirWatcher != null) return;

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
        WatchDirectory();

        var cutoff = DateTime.Now - TimeSpan.FromHours(24);
        var files = Directory.GetFiles(LogDirectory, "*.txt")
            .Where(f => File.GetLastWriteTime(f) >= cutoff)
            .OrderByDescending(f => File.GetLastWriteTime(f)); // newest first so active file wins per character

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

            CombatTracker tracker;
            LogWatcher watcher;
            LogWatcher? oldWatcher = null;
            bool isNew;

            lock (_clientsLock)
            {
                if (_clients.TryGetValue(name, out var existing))
                {
                    // Keep existing watcher unless the new file is strictly newer (new game session)
                    if (File.GetLastWriteTime(filePath) <= File.GetLastWriteTime(existing.watcher.FilePath))
                        return;
                    oldWatcher = existing.watcher;
                    tracker = existing.tracker;
                    isNew = false;
                }
                else
                {
                    tracker = new CombatTracker(name);
                    isNew = true;
                }

                watcher = new LogWatcher(filePath);
                _clients[name] = (tracker, watcher);
            }

            oldWatcher?.Dispose();

            watcher.LinesReceived += (_, lines) =>
            {
                foreach (var line in lines)
                {
                    var parsed = LogParser.ParseLine(line);
                    if (parsed != null)
                    {
                        tracker.ProcessLine(parsed);
                        App.NotificationService.ProcessLine(parsed);
                    }
                    LineReceived?.Invoke(this, line);
                }
            };

            watcher.NewLoginDetected += (_, _) =>
            {
                if (App.Settings.AutoResetOnNewLogin)
                    tracker.Reset();
            };

            watcher.Start();
            if (isNew)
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

    public IReadOnlyList<CombatTracker> GetAllTrackers()
    {
        lock (_clientsLock)
            return _clients.Values.Select(c => c.tracker).ToList();
    }

    public void Dispose()
    {
        _pollTimer.Dispose();
        _dirWatcher?.Dispose();
        foreach (var (_, watcher) in _clients.Values)
            watcher.Dispose();
    }
}
