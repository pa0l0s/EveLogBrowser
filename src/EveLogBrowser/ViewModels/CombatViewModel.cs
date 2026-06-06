// src/EveLogBrowser/ViewModels/CombatViewModel.cs
using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using EveLogBrowser.Models;
using EveLogBrowser.Services;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace EveLogBrowser.ViewModels;

public partial class CombatViewModel : ObservableObject
{
    private CombatTracker? _tracker;

    // Dealt series — one per damage type
    private readonly ObservableCollection<DateTimePoint?> _dealtEM      = new();
    private readonly ObservableCollection<DateTimePoint?> _dealtThermal = new();
    private readonly ObservableCollection<DateTimePoint?> _dealtKinetic = new();
    private readonly ObservableCollection<DateTimePoint?> _dealtExpl    = new();

    // Taken series
    private readonly ObservableCollection<DateTimePoint?> _takenEM      = new();
    private readonly ObservableCollection<DateTimePoint?> _takenThermal = new();
    private readonly ObservableCollection<DateTimePoint?> _takenKinetic = new();
    private readonly ObservableCollection<DateTimePoint?> _takenExpl    = new();

    public ISeries[] Series { get; }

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
            // Events fire on background thread — dispatch to UI thread before touching collections
            tracker.DealtHit += (_, point) => Application.Current.Dispatcher.BeginInvoke(() => OnNewDealtPoint(point));
            tracker.TakenHit += (_, point) => Application.Current.Dispatcher.BeginInvoke(() => OnNewTakenPoint(point));
            tracker.SessionReset += (_, _) => Application.Current.Dispatcher.BeginInvoke(ClearAll);
        };
    }

    // Called on UI thread (already dispatched by the subscriber above)
    private void OnNewDealtPoint(DamageChartPoint p)
    {
        AppendToType(p, _dealtEM, _dealtThermal, _dealtKinetic, _dealtExpl);
        if (_tracker == null) return;
        TotalDealt           = _tracker.GetTotalDealt();
        DealtEM_Total        = _tracker.GetTotalDealtByType(DamageType.EM);
        DealtThermal_Total   = _tracker.GetTotalDealtByType(DamageType.Thermal);
        DealtKinetic_Total   = _tracker.GetTotalDealtByType(DamageType.Kinetic);
        DealtExplosive_Total = _tracker.GetTotalDealtByType(DamageType.Explosive);
    }

    private void OnNewTakenPoint(DamageChartPoint p)
    {
        AppendToType(p, _takenEM, _takenThermal, _takenKinetic, _takenExpl);
        if (_tracker == null) return;
        TotalTaken           = _tracker.GetTotalTaken();
        TakenEM_Total        = _tracker.GetTotalTakenByType(DamageType.EM);
        TakenThermal_Total   = _tracker.GetTotalTakenByType(DamageType.Thermal);
        TakenKinetic_Total   = _tracker.GetTotalTakenByType(DamageType.Kinetic);
        TakenExplosive_Total = _tracker.GetTotalTakenByType(DamageType.Explosive);
    }

    private static void AppendToType(
        DamageChartPoint p,
        ObservableCollection<DateTimePoint?> em,
        ObservableCollection<DateTimePoint?> thermal,
        ObservableCollection<DateTimePoint?> kinetic,
        ObservableCollection<DateTimePoint?> expl)
    {
        var pt = new DateTimePoint(p.Timestamp, p.Amount);
        em.Add     (p.Type == DamageType.EM        ? pt : null);
        thermal.Add(p.Type == DamageType.Thermal   ? pt : null);
        kinetic.Add(p.Type == DamageType.Kinetic   ? pt : null);
        expl.Add   (p.Type == DamageType.Explosive ? pt : null);
    }

    private void ClearAll()
    {
        _dealtEM.Clear(); _dealtThermal.Clear(); _dealtKinetic.Clear(); _dealtExpl.Clear();
        _takenEM.Clear(); _takenThermal.Clear(); _takenKinetic.Clear(); _takenExpl.Clear();
        TotalDealt = TotalTaken = 0;
    }

    private ISeries[] BuildSeries()
    {
        static LineSeries<DateTimePoint?> MakeSeries(
            string name,
            ObservableCollection<DateTimePoint?> values,
            SKColor color) => new()
        {
            Name = name,
            Values = values,
            Stroke = new SolidColorPaint(color) { StrokeThickness = 2.5f },
            Fill = new SolidColorPaint(color.WithAlpha(20)),
            GeometrySize = 0,
            LineSmoothness = 0.3
        };

        return
        [
            MakeSeries("Dealt EM",       _dealtEM,      new SKColor(0x3a, 0x7b, 0xd5)),
            MakeSeries("Dealt Thermal",  _dealtThermal, new SKColor(0xcc, 0x33, 0x33)),
            MakeSeries("Dealt Kinetic",  _dealtKinetic, new SKColor(0x88, 0x88, 0x88)),
            MakeSeries("Dealt Expl",     _dealtExpl,    new SKColor(0xd4, 0xa0, 0x17)),
            MakeSeries("Taken EM",       _takenEM,      new SKColor(0x3a, 0x7b, 0xd5)),
            MakeSeries("Taken Thermal",  _takenThermal, new SKColor(0xcc, 0x33, 0x33)),
            MakeSeries("Taken Kinetic",  _takenKinetic, new SKColor(0x88, 0x88, 0x88)),
            MakeSeries("Taken Expl",     _takenExpl,    new SKColor(0xd4, 0xa0, 0x17)),
        ];
    }
}
