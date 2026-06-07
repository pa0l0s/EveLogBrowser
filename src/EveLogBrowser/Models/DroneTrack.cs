// src/EveLogBrowser/Models/DroneTrack.cs
using CommunityToolkit.Mvvm.ComponentModel;

namespace EveLogBrowser.Models;

public partial class DroneTrack : ObservableObject
{
    private readonly object _lock = new();
    private readonly List<DateTime> _hitTimes = new();

    public string Name { get; }

    [ObservableProperty] private int _estimatedCount;
    [ObservableProperty] private int _totalHits;
    [ObservableProperty] private int _totalDamage;
    [ObservableProperty] private DateTime _lastSeen;
    [ObservableProperty] private double? _cycleSec;
    [ObservableProperty] private int _dps;

    public DroneTrack(string name) => Name = name;

    public void AddHit(DateTime ts, int damage)
    {
        List<DateTime> snapshot;
        lock (_lock)
        {
            _hitTimes.Add(ts);
            snapshot = _hitTimes.ToList();
        }

        TotalHits++;
        TotalDamage += damage;
        LastSeen = ts;

        // Estimated count = max hits within a 1.5-second window (log timestamps are 1s precision)
        var sameSecCount = snapshot.Count(t => Math.Abs((t - ts).TotalSeconds) < 1.5);
        if (sameSecCount > EstimatedCount) EstimatedCount = sameSecCount;

        UpdateCycleTime(snapshot);

        // DPS = total damage / total elapsed (useful overview; divide by count for per-drone)
        if (snapshot.Count >= 2)
        {
            var elapsed = (snapshot[^1] - snapshot[0]).TotalSeconds;
            if (elapsed > 0) Dps = (int)(TotalDamage / elapsed);
        }
    }

    private void UpdateCycleTime(List<DateTime> times)
    {
        if (times.Count < 2) return;

        // Identify volley starts: first hit after a > 2 second gap
        var volleys = new List<DateTime> { times[0] };
        for (int i = 1; i < times.Count; i++)
            if ((times[i] - times[i - 1]).TotalSeconds > 2.0)
                volleys.Add(times[i]);

        if (volleys.Count < 2) return;

        var intervals = volleys.Zip(volleys.Skip(1), (a, b) => (b - a).TotalSeconds).ToList();
        CycleSec = Math.Round(intervals.Average(), 1);
    }
}
