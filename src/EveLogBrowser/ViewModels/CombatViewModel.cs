using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using EveLogBrowser.Models;
using EveLogBrowser.Services;
using LiveChartsCore.Defaults;

namespace EveLogBrowser.ViewModels;

public partial class CombatViewModel : ObservableObject
{
    private CombatTracker? _tracker;

    // Public so DpsChartControl can bind to them directly
    public ObservableCollection<DateTimePoint?> DealtBars { get; } = new();
    public ObservableCollection<DateTimePoint?> TakenBars { get; } = new();
    public ObservableCollection<DateTimePoint?> DealtAvg  { get; } = new();
    public ObservableCollection<DateTimePoint?> TakenAvg  { get; } = new();

    private readonly DispatcherTimer _chartTimer;
    private const int AvgWindowSec = 30;

    [ObservableProperty] private int _totalDealt;
    [ObservableProperty] private int _totalTaken;
    [ObservableProperty] private int _dealtEM_Total;
    [ObservableProperty] private int _dealtThermal_Total;
    [ObservableProperty] private int _dealtKinetic_Total;
    [ObservableProperty] private int _dealtExplosive_Total;
    [ObservableProperty] private int _dealtUnknown_Total;
    [ObservableProperty] private int _takenEM_Total;
    [ObservableProperty] private int _takenThermal_Total;
    [ObservableProperty] private int _takenKinetic_Total;
    [ObservableProperty] private int _takenExplosive_Total;
    [ObservableProperty] private int _takenUnknown_Total;

    public CombatViewModel(ClientManager clientManager)
    {
        _chartTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _chartTimer.Tick += (_, _) => PruneWindow();
        _chartTimer.Start();

        clientManager.ClientAdded += (_, tracker) => AttachTracker(tracker);
        foreach (var tracker in clientManager.GetAllTrackers())
            AttachTracker(tracker);
    }

    private void AttachTracker(CombatTracker tracker)
    {
        _tracker = tracker;
        tracker.DealtHit += (_, p) => Application.Current.Dispatcher.BeginInvoke(() => OnNewDealtPoint(p));
        tracker.TakenHit += (_, p) => Application.Current.Dispatcher.BeginInvoke(() => OnNewTakenPoint(p));
        tracker.SessionReset += (_, _) => Application.Current.Dispatcher.BeginInvoke(ClearAll);
    }

    private void PruneWindow()
    {
        var min = DateTime.UtcNow - TimeSpan.FromMinutes(App.Settings.ChartWindowMinutes);
        bool pd = false, pt = false;
        while (DealtBars.Count > 0 && DealtBars[0]?.DateTime < min) { DealtBars.RemoveAt(0); pd = true; }
        while (TakenBars.Count > 0 && TakenBars[0]?.DateTime < min) { TakenBars.RemoveAt(0); pt = true; }
        if (pd) RebuildAvg(DealtBars, DealtAvg, App.Settings.ChartPeriodSeconds);
        if (pt) RebuildAvg(TakenBars, TakenAvg, App.Settings.ChartPeriodSeconds);
    }

    private void OnNewDealtPoint(DamageChartPoint p)
    {
        AddToBucket(p.Timestamp, p.Amount, DealtBars, App.Settings.ChartPeriodSeconds);
        RebuildAvg(DealtBars, DealtAvg, App.Settings.ChartPeriodSeconds);
        TotalDealt         += p.Amount;
        DealtUnknown_Total += p.Amount; // all damage is Unknown until type detection is implemented
    }

    private void OnNewTakenPoint(DamageChartPoint p)
    {
        AddToBucket(p.Timestamp, p.Amount, TakenBars, App.Settings.ChartPeriodSeconds);
        RebuildAvg(TakenBars, TakenAvg, App.Settings.ChartPeriodSeconds);
        TotalTaken         += p.Amount;
        TakenUnknown_Total += p.Amount;
    }

    private void ClearAll()
    {
        DealtBars.Clear(); TakenBars.Clear();
        DealtAvg.Clear();  TakenAvg.Clear();
        TotalDealt = TotalTaken = 0;
        DealtEM_Total = DealtThermal_Total = DealtKinetic_Total = DealtExplosive_Total = DealtUnknown_Total = 0;
        TakenEM_Total = TakenThermal_Total = TakenKinetic_Total = TakenExplosive_Total = TakenUnknown_Total = 0;
    }

    private static DateTime FloorToPeriod(DateTime utc, int periodSec)
    {
        var ticks = TimeSpan.FromSeconds(periodSec).Ticks;
        return new DateTime((utc.Ticks / ticks) * ticks, DateTimeKind.Utc);
    }

    private static void AddToBucket(
        DateTime ts, int amount,
        ObservableCollection<DateTimePoint?> bars, int periodSec)
    {
        var bucket = FloorToPeriod(ts, periodSec);
        if (bars.Count > 0 && bars[^1]?.DateTime == bucket)
        {
            var prev = (int)(bars[^1]!.Value ?? 0);
            bars[bars.Count - 1] = new DateTimePoint(bucket, prev + amount);
        }
        else
        {
            bars.Add(new DateTimePoint(bucket, amount));
        }
    }

    private static void RebuildAvg(
        ObservableCollection<DateTimePoint?> bars,
        ObservableCollection<DateTimePoint?> avg,
        int periodSec)
    {
        avg.Clear();
        for (int i = 0; i < bars.Count; i++)
        {
            var dt     = bars[i]!.DateTime;
            var cutoff = dt - TimeSpan.FromSeconds(AvgWindowSec - periodSec);
            double sum = 0;
            int first  = i;
            for (int j = i; j >= 0 && bars[j]!.DateTime >= cutoff; j--)
            {
                sum  += bars[j]!.Value ?? 0;
                first = j;
            }
            var coveredSec = (dt - bars[first]!.DateTime).TotalSeconds + periodSec;
            avg.Add(new DateTimePoint(dt, coveredSec > 0 ? sum / coveredSec : 0));
        }
    }
}
