using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using EveLogBrowser.Models;
using EveLogBrowser.Services;

namespace EveLogBrowser.ViewModels;

public partial class LogiViewModel : ObservableObject
{
    public ObservableCollection<LogiRecord> Records { get; } = new();

    [ObservableProperty] private int _totalShield;
    [ObservableProperty] private int _totalArmor;
    [ObservableProperty] private int _totalCap;

    public int GrandTotal => TotalShield + TotalArmor + TotalCap;

    private readonly Dictionary<string, LogiRecord> _byPilot = new();

    public LogiViewModel(ClientManager clientManager)
    {
        clientManager.ClientAdded += (_, tracker) => AttachTracker(tracker);
        foreach (var tracker in clientManager.GetAllTrackers())
            AttachTracker(tracker);
    }

    private void AttachTracker(CombatTracker tracker)
    {
        tracker.LogiRepaired += (_, logi) => Application.Current.Dispatcher.BeginInvoke(() => AddLogi(logi));
        tracker.SessionReset += (_, _) => Application.Current.Dispatcher.BeginInvoke(ClearAll);
    }

    private void AddLogi(LogiLine logi)
    {
        if (!_byPilot.TryGetValue(logi.PilotName, out var rec))
        {
            rec = new LogiRecord(logi.PilotName);
            _byPilot[logi.PilotName] = rec;
            Records.Add(rec);
        }

        rec.AddAmount(logi.LogiType, logi.Amount);

        switch (logi.LogiType)
        {
            case LogiType.Shield:     TotalShield += logi.Amount; break;
            case LogiType.Armor:      TotalArmor  += logi.Amount; break;
            case LogiType.Capacitor:  TotalCap    += logi.Amount; break;
        }

        OnPropertyChanged(nameof(GrandTotal));
    }

    private void ClearAll()
    {
        Records.Clear();
        _byPilot.Clear();
        TotalShield = 0;
        TotalArmor  = 0;
        TotalCap    = 0;
        OnPropertyChanged(nameof(GrandTotal));
    }
}
