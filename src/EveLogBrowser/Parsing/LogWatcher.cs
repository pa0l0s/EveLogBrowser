// src/EveLogBrowser/Parsing/LogWatcher.cs
using System.IO;
using System.Text;
using System.Timers;

namespace EveLogBrowser.Parsing;

public sealed class LogWatcher : IDisposable
{
    private readonly string _filePath;
    private readonly object _lock = new();
    private FileSystemWatcher? _watcher;
    private System.Timers.Timer? _pollTimer;
    private long _lastPosition;
    private Encoding _encoding = Encoding.UTF8;
    private const int ReadBufferBytes = 256 * 1024; // 256 KB per poll tick

    public event EventHandler<IReadOnlyList<string>>? LinesReceived;
    public event EventHandler? NewLoginDetected;

    public string FilePath => _filePath;

    public LogWatcher(string filePath)
    {
        _filePath = filePath;
    }

    public void Start()
    {
        _watcher?.Dispose();
        _pollTimer?.Dispose();

        // Detect encoding from BOM, then start from beginning to replay session history
        if (File.Exists(_filePath))
        {
            _encoding = DetectEncoding(_filePath);
            _lastPosition = 0;
        }

        var dir = Path.GetDirectoryName(_filePath)!;
        var filename = Path.GetFileName(_filePath);

        _watcher = new FileSystemWatcher(dir, filename)
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size,
            EnableRaisingEvents = true
        };
        _watcher.Changed += OnFileChanged;

        // Polling fallback: FSW can miss events when EVE writes buffered output
        _pollTimer = new System.Timers.Timer(1000) { AutoReset = true };
        _pollTimer.Elapsed += OnPollTick;
        _pollTimer.Start();
    }

    private void OnPollTick(object? sender, ElapsedEventArgs e) => TryReadAndFire();

    private void OnFileChanged(object sender, FileSystemEventArgs e) => TryReadAndFire();

    private void TryReadAndFire()
    {
        try
        {
            List<string> lines;
            lock (_lock) { lines = ReadNewLines(); }
            if (lines.Count == 0) return;

            if (SessionDetector.IsNewLoginBlock(lines))
                NewLoginDetected?.Invoke(this, EventArgs.Empty);

            LinesReceived?.Invoke(this, lines);
        }
        catch (IOException) { }
    }

    private List<string> ReadNewLines()
    {
        var lines = new List<string>();

        using var stream = new FileStream(
            _filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

        var available = stream.Length - _lastPosition;
        if (available <= 0) return lines;

        stream.Seek(_lastPosition, SeekOrigin.Begin);

        // Read raw bytes and decode manually so we only advance past COMPLETE lines.
        // StreamReader read-ahead can consume bytes from a partial line and leave
        // _lastPosition pointing past the start of that line on the next poll.
        var toRead = (int)Math.Min(available, ReadBufferBytes);
        var buffer = new byte[toRead];
        var bytesRead = stream.Read(buffer, 0, toRead);
        if (bytesRead == 0) return lines;

        var text = _encoding.GetString(buffer, 0, bytesRead);

        var lastNewline = text.LastIndexOf('\n');
        if (lastNewline < 0) return lines; // partial line only — wait for newline

        var completeText = text[..(lastNewline + 1)];
        _lastPosition += _encoding.GetByteCount(completeText);

        // Return ALL complete lines in the buffer — never drop any by capping the count.
        // Position is advanced exactly by the bytes of lines we return, so nothing is lost.
        foreach (var rawLine in completeText.Split('\n'))
        {
            var trimmed = rawLine.TrimEnd('\r');
            if (!string.IsNullOrWhiteSpace(trimmed))
                lines.Add(trimmed);
        }

        return lines;
    }

    private static Encoding DetectEncoding(string filePath)
    {
        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var bom = new byte[2];
        if (stream.Read(bom, 0, 2) == 2 && bom[0] == 0xFF && bom[1] == 0xFE)
            return Encoding.Unicode;
        return Encoding.UTF8;
    }

    public void Dispose()
    {
        _watcher?.Dispose();
        _pollTimer?.Dispose();
    }
}
