// tests/EveLogBrowser.Tests/Services/CombatTrackerTests.cs
using EveLogBrowser.Models;
using EveLogBrowser.Services;
using FluentAssertions;

namespace EveLogBrowser.Tests.Services;

public class CombatTrackerTests
{
    private static DamageTakenLine MakeTaken(int amount, DamageType type, DateTime? at = null) =>
        new(at ?? DateTime.UtcNow, "Attacker", amount, type);

    private static DamageDealtLine MakeDealt(int amount, DamageType type, DateTime? at = null) =>
        new(at ?? DateTime.UtcNow, "Weapon", "Target", amount, type);

    [Fact]
    public void AddTakenHit_IncrementsTotal()
    {
        var tracker = new CombatTracker("Char");
        tracker.ProcessLine(MakeTaken(100, DamageType.Kinetic));
        tracker.GetTotalTaken().Should().Be(100);
    }

    [Fact]
    public void AddDealtHit_IncrementsTotal()
    {
        var tracker = new CombatTracker("Char");
        tracker.ProcessLine(MakeDealt(200, DamageType.EM));
        tracker.GetTotalDealt().Should().Be(200);
    }

    [Fact]
    public void GetTotalByType_CountsCorrectly()
    {
        var tracker = new CombatTracker("Char");
        tracker.ProcessLine(MakeTaken(100, DamageType.Kinetic));
        tracker.ProcessLine(MakeTaken(50, DamageType.Kinetic));
        tracker.ProcessLine(MakeTaken(80, DamageType.Thermal));
        tracker.GetTotalTakenByType(DamageType.Kinetic).Should().Be(150);
        tracker.GetTotalTakenByType(DamageType.Thermal).Should().Be(80);
        tracker.GetTotalTakenByType(DamageType.EM).Should().Be(0);
    }

    [Fact]
    public void GetRollingDps_Only10SecondWindow()
    {
        var tracker = new CombatTracker("Char");
        var old = DateTime.UtcNow - TimeSpan.FromSeconds(15);
        var recent = DateTime.UtcNow - TimeSpan.FromSeconds(5);
        tracker.ProcessLine(MakeDealt(1000, DamageType.Kinetic, old));
        tracker.ProcessLine(MakeDealt(200, DamageType.Kinetic, recent));
        // Only recent hit counts in 10s window; 200/10 = 20
        tracker.GetRollingDealtDps().Should().Be(20);
    }

    [Fact]
    public void Reset_ClearsAllData()
    {
        var tracker = new CombatTracker("Char");
        tracker.ProcessLine(MakeTaken(500, DamageType.EM));
        tracker.ProcessLine(MakeDealt(300, DamageType.Thermal));
        tracker.Reset();
        tracker.GetTotalTaken().Should().Be(0);
        tracker.GetTotalDealt().Should().Be(0);
        tracker.GetAttackersSortedByDamage().Should().BeEmpty();
    }

    [Fact]
    public void GetAttackers_SortedByTotalDamage()
    {
        var tracker = new CombatTracker("Char");
        tracker.ProcessLine(new DamageTakenLine(DateTime.UtcNow, "Bob", 300, DamageType.Kinetic));
        tracker.ProcessLine(new DamageTakenLine(DateTime.UtcNow, "Alice", 500, DamageType.EM));
        tracker.ProcessLine(new DamageTakenLine(DateTime.UtcNow, "Bob", 201, DamageType.Thermal));
        var attackers = tracker.GetAttackersSortedByDamage();
        attackers[0].Name.Should().Be("Bob");
        attackers[0].TotalDamage.Should().Be(501);
        attackers[1].Name.Should().Be("Alice");
    }

    [Fact]
    public void UpdateSystem_ChangesCurrentSystem()
    {
        var tracker = new CombatTracker("Char");
        tracker.ProcessLine(new SystemChangeLine(DateTime.UtcNow, "Jita"));
        tracker.CurrentSystem.Should().Be("Jita");
    }
}
