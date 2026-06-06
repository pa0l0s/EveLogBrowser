// src/EveLogBrowser/Parsing/LogWatcher.cs
using System.IO;
using System.Text;

namespace EveLogBrowser.Parsing;

public sealed class LogWatcher : IDisposable
{
    private readonly string _filePath;
    private readonly object _lock = new();
    private FileSystemWatcher? _watcher;
    private long _lastPosition;
    private Encoding _encoding = Encoding.UTF8;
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
        _watcher?.Dispose();
        _watcher = null;

        // Detect encoding from BOM, then seek to end for live-tail
        if (File.Exists(_filePath))
        {
            _encoding = DetectEncoding(_filePath);
            _lastPosition = new FileInfo(_filePath).Length;
        }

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
            List<string> lines;
            lock (_lock) { lines = ReadNewLines(); }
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

        using var reader = new StreamReader(stream, _encoding, detectEncodingFromByteOrderMarks: false);

        while (lines.Count < MaxLinesPerBatch)
        {
            var line = reader.ReadLine();
            if (line == null) break;
            lines.Add(line);
        }

        _lastPosition = stream.Position;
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
    }
}
