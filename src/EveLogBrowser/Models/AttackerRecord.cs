namespace EveLogBrowser.Models;

public class AttackerRecord
{
    private readonly object _lock = new();

    public string Name { get; }
    public int TotalDamage { get; private set; }
    public Dictionary<DamageType, int> ByType { get; } = new();

    // Helper properties for XAML binding (enum keys can't be used as indexers in WPF bindings)
    public int EMDamage        => ByType.GetValueOrDefault(DamageType.EM);
    public int ThermalDamage   => ByType.GetValueOrDefault(DamageType.Thermal);
    public int KineticDamage   => ByType.GetValueOrDefault(DamageType.Kinetic);
    public int ExplosiveDamage => ByType.GetValueOrDefault(DamageType.Explosive);

    public AttackerRecord(string name) => Name = name;

    public void AddHit(int amount, DamageType type)
    {
        lock (_lock)
        {
            TotalDamage += amount;
            ByType[type] = ByType.GetValueOrDefault(type) + amount;
        }
    }
}
