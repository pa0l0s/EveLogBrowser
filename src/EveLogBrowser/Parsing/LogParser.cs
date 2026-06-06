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
            if (!int.TryParse(taken.Groups[1].Value, out var amount)) return null;
            var attacker = taken.Groups[2].Value;
            var module = taken.Groups[3].Value;
            return new DamageTakenLine(timestamp, attacker, amount, ExtractDamageType(module));
        }

        var dealt = DamageDealtRegex.Match(body);
        if (dealt.Success)
        {
            if (!int.TryParse(dealt.Groups[1].Value, out var amount)) return null;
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
