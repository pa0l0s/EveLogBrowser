using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using EveLogBrowser.Models;
using EveLogBrowser.Services;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace EveLogBrowser.ViewModels;

public partial class CombatViewModel : ObservableObject
{
    private CombatTracker? _tracker;

    private readonly ObservableCollection<DateTimePoint?> _dealt = new();
    private readonly ObservableCollection<DateTimePoint?> _taken = new();

    public ISeries[] Series { get; }

    public ICartesianAxis[] XAxes { get; } =
        [new Axis { LabelsPaint = null, SeparatorsPaint = null }];
    public ICartesianAxis[] YAxes { get; } =
        [new Axis { LabelsPaint = null, SeparatorsPaint = null, MinLimit = 0 }];

    [ObservableProperty] private int _totalDealt;
    [ObservableProperty] private int _totalTaken;
    [ObservableProperty] private int _dealtEM_Total;
    [ObservableProperty] private int _dealtThermal_Total;
    [ObservableProperty] private int _dealtKinetic_Total;
    [ObservableProperty] private int _dealtExplosive_Total;
    [ObservableProperty] private int _takenEM_Total;
    [ObservableProperty] private int _takenThermal_Total;
    [ObservableProperty] private int _takenKinetic_Total;
    [ObservableProperty] private int _takenExplosive_Total;

    public CombatViewModel(ClientManager clientManager)
    {
        Series = BuildSeries();
        clientManager.ClientAdded += (_, tracker) =>
        {
            _tracker = tracker;
            tracker.DealtHit += (_, point) => Application.Current.Dispatcher.BeginInvoke(() => OnNewDealtPoint(point));
            tracker.TakenHit += (_, point) => Application.Current.Dispatcher.BeginInvoke(() => OnNewTakenPoint(point));
            tracker.SessionReset += (_, _) => Application.Current.Dispatcher.BeginInvoke(ClearAll);
        };
    }

    private void OnNewDealtPoint(DamageChartPoint p)
    {
        _dealt.Add(new DateTimePoint(p.Timestamp, p.Amount));
        if (_tracker == null) return;
        TotalDealt           = _tracker.GetTotalDealt();
        DealtEM_Total        = _tracker.GetTotalDealtByType(DamageType.EM);
        DealtThermal_Total   = _tracker.GetTotalDealtByType(DamageType.Thermal);
        DealtKinetic_Total   = _tracker.GetTotalDealtByType(DamageType.Kinetic);
        DealtExplosive_Total = _tracker.GetTotalDealtByType(DamageType.Explosive);
    }

    private void OnNewTakenPoint(DamageChartPoint p)
    {
        _taken.Add(new DateTimePoint(p.Timestamp, p.Amount));
        if (_tracker == null) return;
        TotalTaken           = _tracker.GetTotalTaken();
        TakenEM_Total        = _tracker.GetTotalTakenByType(DamageType.EM);
        TakenThermal_Total   = _tracker.GetTotalTakenByType(DamageType.Thermal);
        TakenKinetic_Total   = _tracker.GetTotalTakenByType(DamageType.Kinetic);
        TakenExplosive_Total = _tracker.GetTotalTakenByType(DamageType.Explosive);
    }

    private void ClearAll()
    {
        _dealt.Clear();
        _taken.Clear();
        TotalDealt = TotalTaken = 0;
        DealtEM_Total = DealtThermal_Total = DealtKinetic_Total = DealtExplosive_Total = 0;
        TakenEM_Total = TakenThermal_Total = TakenKinetic_Total = TakenExplosive_Total = 0;
    }

    private ISeries[] BuildSeries() =>
    [
        new LineSeries<DateTimePoint?>
        {
            Name = "Dealt",
            Values = _dealt,
            Stroke = new SolidColorPaint(new SKColor(0xff, 0xff, 0xff)) { StrokeThickness = 2f },
            Fill = new SolidColorPaint(new SKColor(0xff, 0xff, 0xff, 15)),
            GeometrySize = 0,
            LineSmoothness = 0.3
        },
        new LineSeries<DateTimePoint?>
        {
            Name = "Taken",
            Values = _taken,
            Stroke = new SolidColorPaint(new SKColor(0xcc, 0x33, 0x33)) { StrokeThickness = 2f },
            Fill = new SolidColorPaint(new SKColor(0xcc, 0x33, 0x33, 15)),
            GeometrySize = 0,
            LineSmoothness = 0.3
        },
    ];
}
