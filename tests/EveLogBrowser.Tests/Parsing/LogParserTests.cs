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
                DamageType.Unknown));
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
                DamageType.Unknown));
    }

    [Fact]
    public void ParseLine_DamageTaken_EmModule_ReturnsUnknown()
    {
        var line = "[ 2024.01.15 18:22:33 ] (combat) 80 from Guristas - Mjolnir Torpedo";
        var result = (DamageTakenLine)LogParser.ParseLine(line)!;
        result.DamageType.Should().Be(DamageType.Unknown);
    }

    [Fact]
    public void ParseLine_DamageTaken_ThermalModule_ReturnsUnknown()
    {
        var line = "[ 2024.01.15 18:22:33 ] (combat) 90 from Rat - Inferno Heavy Missile";
        var result = (DamageTakenLine)LogParser.ParseLine(line)!;
        result.DamageType.Should().Be(DamageType.Unknown);
    }

    [Fact]
    public void ParseLine_DamageTaken_ExplosiveModule_ReturnsUnknown()
    {
        var line = "[ 2024.01.15 18:22:33 ] (combat) 90 from Rat - Nova Torpedo";
        var result = (DamageTakenLine)LogParser.ParseLine(line)!;
        result.DamageType.Should().Be(DamageType.Unknown);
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

    [Fact]
    public void ParseLine_CombatLineWithUnrecognisedBody_ReturnsNull()
    {
        var line = "[ 2024.01.15 18:22:33 ] (combat) warp disruption field active";
        LogParser.ParseLine(line).Should().BeNull();
    }
}
