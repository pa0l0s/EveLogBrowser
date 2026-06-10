// src/EveLogBrowser/Services/CombatTracker.cs
using EveLogBrowser.Models;

namespace EveLogBrowser.Services;

public class CombatTracker
{
    private readonly object _lock = new();
    private readonly List<DamageTakenLine> _taken = new();
    private readonly List<DamageDealtLine> _dealt = new();
    private readonly List<LogiLine> _logi = new();
    private readonly Dictionary<string, AttackerRecord> _attackers = new();

    public string CharacterName { get; }
    public string CurrentSystem { get; private set; } = "Unknown";

    // Events raised on the background thread — subscribers must dispatch to UI thread themselves
    public event EventHandler<DamageChartPoint>? DealtHit;
    public event EventHandler<DamageChartPoint>? TakenHit;
    public event EventHandler<string>? EnemyDetected;   // pilot name
    public event EventHandler<LogiLine>? LogiRepaired;
    public event EventHandler? SessionReset;

    public CombatTracker(string characterName) => CharacterName = characterName;

    // Normalizes "Eddik[TRX26](Hyperion)" → "Eddik" so damage and EWAR entries for the same
    // pilot share one dictionary slot even though the log formats differ.
    private static string PilotKey(string rawName)
    {
        var idx = rawName.IndexOf('[');
        return idx > 0 ? rawName[..idx].Trim() : rawName.Trim();
    }

    public void ProcessLine(LogLine line)
    {
        switch (line)
        {
            case DamageTakenLine taken:
            {
                var key = PilotKey(taken.AttackerName);
                lock (_lock)
                {
                    _taken.Add(taken);
                    if (!_attackers.TryGetValue(key, out var rec))
                    {
                        rec = new AttackerRecord(taken.AttackerName);
                        _attackers[key] = rec;
                    }
                    rec.AddHit(taken.Amount, taken.DamageType);
                }
                TakenHit?.Invoke(this, new DamageChartPoint(taken.Timestamp, taken.Amount, taken.DamageType, taken.AttackerName, taken.WeaponName));
                break;
            }

            case DamageDealtLine dealt:
                lock (_lock) { _dealt.Add(dealt); }
                DealtHit?.Invoke(this, new DamageChartPoint(dealt.Timestamp, dealt.Amount, dealt.DamageType));
                break;

            case EwarLine ewar:
            {
                var key = ewar.PilotName;
                bool isNew;
                lock (_lock)
                {
                    isNew = !_attackers.ContainsKey(key);
                    if (isNew)
                        _attackers[key] = new AttackerRecord(ewar.PilotName);
                }
                if (isNew)
                    EnemyDetected?.Invoke(this, ewar.PilotName);
                break;
            }

            case LogiLine logi:
                lock (_lock) { _logi.Add(logi); }
                LogiRepaired?.Invoke(this, logi);
                break;

            case SystemChangeLine sys:
                CurrentSystem = sys.SystemName;
                break;
        }
    }

    public int GetTotalTaken()
    {
        lock (_lock) return _taken.Sum(t => t.Amount);
    }

    public int GetTotalDealt()
    {
        lock (_lock) return _dealt.Sum(d => d.Amount);
    }

    public int GetTotalTakenByType(DamageType type)
    {
        lock (_lock) return _taken.Where(t => t.DamageType == type).Sum(t => t.Amount);
    }

    public int GetTotalDealtByType(DamageType type)
    {
        lock (_lock) return _dealt.Where(d => d.DamageType == type).Sum(d => d.Amount);
    }

    public int GetAvgDealtDps()
    {
        lock (_lock)
        {
            if (_dealt.Count == 0) return 0;
            var elapsed = Math.Max(1.0, (DateTime.UtcNow - _dealt[0].Timestamp).TotalSeconds);
            return (int)(_dealt.Sum(d => d.Amount) / elapsed);
        }
    }

    public int GetAvgTakenDps()
    {
        lock (_lock)
        {
            if (_taken.Count == 0) return 0;
            var elapsed = Math.Max(1.0, (DateTime.UtcNow - _taken[0].Timestamp).TotalSeconds);
            return (int)(_taken.Sum(t => t.Amount) / elapsed);
        }
    }

    public int GetRollingDealtDps()
    {
        var cutoff = DateTime.UtcNow - TimeSpan.FromSeconds(10);
        lock (_lock)
            return _dealt.Where(d => d.Timestamp >= cutoff).Sum(d => d.Amount) / 10;
    }

    public int GetRollingTakenDps()
    {
        var cutoff = DateTime.UtcNow - TimeSpan.FromSeconds(10);
        lock (_lock)
            return _taken.Where(t => t.Timestamp >= cutoff).Sum(t => t.Amount) / 10;
    }

    public List<AttackerRecord> GetAttackersSortedByDamage()
    {
        lock (_lock)
            return _attackers.Values.OrderByDescending(a => a.TotalDamage).ToList();
    }

    public void Reset()
    {
        lock (_lock)
        {
            _taken.Clear();
            _dealt.Clear();
            _logi.Clear();
            _attackers.Clear();
        }
        SessionReset?.Invoke(this, EventArgs.Empty);
    }
}
