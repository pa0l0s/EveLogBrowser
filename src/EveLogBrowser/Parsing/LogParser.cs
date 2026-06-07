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

    // "Jumping from Korama to Malkalen"
    private static readonly Regex JumpRegex =
        new(@"^Jumping from .+ to (.+)$", RegexOptions.Compiled);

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
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal);
        var category = lineMatch.Groups[2].Value;
        var body = lineMatch.Groups[3].Value.Trim();

        if (category == "combat")
            return ParseCombat(timestamp, body);

        var jump = JumpRegex.Match(body);
        if (jump.Success)
            return new SystemChangeLine(timestamp, jump.Groups[1].Value);

        return new NotificationLine(timestamp, body);
    }

    private static LogLine? ParseCombat(DateTime timestamp, string body)
    {
        var taken = DamageTakenRegex.Match(body);
        if (taken.Success)
        {
            if (!int.TryParse(taken.Groups[1].Value, out var amount)) return null;
            var attacker = taken.Groups[2].Value;
            // "Acolyte I - Glances Off" → weapon = "Acolyte I", hit quality is discarded
            var weaponName = taken.Groups[3].Value.Split(" - ")[0].Trim();
            return new DamageTakenLine(timestamp, attacker, weaponName, amount, ExtractDamageType(weaponName));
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
        // Damage type detection from module/ammo names is not yet implemented.
        // EVE Online logs do not encode damage type directly; a full ammo/drone
        // lookup table would be required. Return Unknown until that is added.
        return DamageType.Unknown;
    }
}
