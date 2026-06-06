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
