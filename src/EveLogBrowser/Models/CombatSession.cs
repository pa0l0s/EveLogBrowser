// src/EveLogBrowser/Models/CombatSession.cs
namespace EveLogBrowser.Models;

public class CombatSession
{
    public string CharacterName { get; }
    public DateTime SessionStart { get; } = DateTime.UtcNow;
    public string CurrentSystem { get; set; } = "Unknown";
    public List<DamageTakenLine> DamageTaken { get; } = new();
    public List<DamageDealtLine> DamageDealt { get; } = new();
    public Dictionary<string, AttackerRecord> Attackers { get; } = new();

    public CombatSession(string characterName) => CharacterName = characterName;
}
