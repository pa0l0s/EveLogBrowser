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

    // "Warp scramble attempt from  Hyperion [TRX26]  [Eddik] - to you!"
    private static readonly Regex EwarRegex =
        new(@"^(.+) attempt from .+\[([^\]]+)\] - to you!$", RegexOptions.Compiled);

    // "468 remote shield boosted by  Loki [CHUJI] [CHUJI]  [Pilot] - - Module"
    private static readonly Regex LogiShieldRegex =
        new(@"^(\d+) remote shield boosted by .+\[([^\]]+)\] - - (.+)$", RegexOptions.Compiled);
    private static readonly Regex LogiArmorRegex =
        new(@"^(\d+) remote armor repaired by .+\[([^\]]+)\] - - (.+)$", RegexOptions.Compiled);
    private static readonly Regex LogiCapRegex =
        new(@"^(\d+) energy transferred by .+\[([^\]]+)\] - - (.+)$", RegexOptions.Compiled);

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
        // EWAR "to you!" must be checked before damage-taken since both can start with digits
        var ewar = EwarRegex.Match(body);
        if (ewar.Success)
            return new EwarLine(timestamp, ewar.Groups[2].Value.Trim(), ewar.Groups[1].Value.Trim());

        var shield = LogiShieldRegex.Match(body);
        if (shield.Success && int.TryParse(shield.Groups[1].Value, out var shAmt))
            return new LogiLine(timestamp, shield.Groups[2].Value.Trim(), shield.Groups[3].Value.Trim(), shAmt, LogiType.Shield);

        var armor = LogiArmorRegex.Match(body);
        if (armor.Success && int.TryParse(armor.Groups[1].Value, out var arAmt))
            return new LogiLine(timestamp, armor.Groups[2].Value.Trim(), armor.Groups[3].Value.Trim(), arAmt, LogiType.Armor);

        var cap = LogiCapRegex.Match(body);
        if (cap.Success && int.TryParse(cap.Groups[1].Value, out var capAmt))
            return new LogiLine(timestamp, cap.Groups[2].Value.Trim(), cap.Groups[3].Value.Trim(), capAmt, LogiType.Capacitor);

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
