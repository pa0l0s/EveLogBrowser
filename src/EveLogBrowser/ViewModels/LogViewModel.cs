using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveLogBrowser.Controls;

namespace EveLogBrowser.ViewModels;

public enum LogFilter { All, Dealt, Taken, Other }

public class LogDisplayLine
{
    public LogFilter Category { get; init; }
    public IReadOnlyList<LogSpan> Spans { get; init; } = Array.Empty<LogSpan>();
}

public partial class LogViewModel : ObservableObject
{
    private readonly List<LogDisplayLine> _allLines = new();

    public ObservableCollection<LogDisplayLine> Lines { get; } = new();

    [ObservableProperty] private LogFilter _activeFilter = LogFilter.All;

    partial void OnActiveFilterChanged(LogFilter value) => RebuildView();

    public void AppendLine(string rawLine)
    {
        Application.Current.Dispatcher.BeginInvoke(() =>
        {
            var line = new LogDisplayLine
            {
                Category = DetectCategory(rawLine),
                Spans    = ParseSpans(rawLine),
            };

            _allLines.Add(line);
            if (_allLines.Count > 2000)
                _allLines.RemoveAt(0);

            if (PassesFilter(line, ActiveFilter))
            {
                Lines.Add(line);
                while (Lines.Count > 2000) Lines.RemoveAt(0);
            }
        });
    }

    [RelayCommand] private void SetFilter(LogFilter f) { ActiveFilter = f; }

    private void RebuildView()
    {
        Lines.Clear();
        foreach (var l in _allLines.Where(l => PassesFilter(l, ActiveFilter)))
            Lines.Add(l);
    }

    private static bool PassesFilter(LogDisplayLine line, LogFilter f) =>
        f == LogFilter.All || line.Category == f;

    private static readonly Regex TagStripRx = new(@"<[^>]+>", RegexOptions.Compiled);

    private static LogFilter DetectCategory(string raw)
    {
        var plain = TagStripRx.Replace(raw, "");
        if (!plain.Contains("(combat)")) return LogFilter.Other;
        if (Regex.IsMatch(plain, @"\d+\s+from\s+"))  return LogFilter.Taken;
        if (Regex.IsMatch(plain, @"\d+\s+to\s+"))    return LogFilter.Dealt;
        return LogFilter.Other;
    }

    private static readonly Regex TokenRx = new(
        @"<color=0x(?<a>[0-9a-fA-F]{2})(?<r>[0-9a-fA-F]{2})(?<g>[0-9a-fA-F]{2})(?<b>[0-9a-fA-F]{2})>|</?b>|<[^>]+>|([^<]+)",
        RegexOptions.Compiled);

    private static readonly Color DefaultColor = Color.FromRgb(0xc8, 0xd8, 0xf0);

    private static IReadOnlyList<LogSpan> ParseSpans(string raw)
    {
        var spans = new List<LogSpan>();
        var currentColor = DefaultColor;
        var bold = false;

        foreach (Match m in TokenRx.Matches(raw))
        {
            if (m.Groups["a"].Success)
            {
                byte a = Convert.ToByte(m.Groups["a"].Value, 16);
                byte r = Convert.ToByte(m.Groups["r"].Value, 16);
                byte g = Convert.ToByte(m.Groups["g"].Value, 16);
                byte b = Convert.ToByte(m.Groups["b"].Value, 16);
                currentColor = a < 0x60 ? DefaultColor : Color.FromArgb(255, r, g, b);
            }
            else if (m.Value == "<b>")  { bold = true;  }
            else if (m.Value == "</b>") { bold = false; }
            else if (m.Value.StartsWith('<')) { /* ignore other tags */ }
            else if (m.Groups[1].Success && m.Value.Length > 0)
            {
                spans.Add(new LogSpan(m.Value, currentColor, bold));
            }
        }

        return spans.Count > 0 ? spans : new[] { new LogSpan(TagStripRx.Replace(raw, ""), DefaultColor, false) };
    }
}
