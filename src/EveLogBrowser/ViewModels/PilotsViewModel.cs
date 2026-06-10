// src/EveLogBrowser/ViewModels/PilotsViewModel.cs
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using CommunityToolkit.Mvvm.Input;
using EveLogBrowser.Models;
using EveLogBrowser.Services;

namespace EveLogBrowser.ViewModels;

public partial class PilotsViewModel
{
    public ObservableCollection<AttackerRecord> Attackers { get; } = new();

    public PilotsViewModel(ClientManager clientManager)
    {
        clientManager.ClientAdded += (_, tracker) => AttachTracker(tracker);
        foreach (var tracker in clientManager.GetAllTrackers())
            AttachTracker(tracker);
    }

    private void AttachTracker(CombatTracker tracker)
    {
        tracker.TakenHit      += (_, _) => RefreshList(tracker);
        tracker.EnemyDetected += (_, _) => RefreshList(tracker);
        tracker.SessionReset  += (_, _) =>
            Application.Current.Dispatcher.BeginInvoke(Attackers.Clear);
    }

    private void RefreshList(CombatTracker tracker)
    {
        Application.Current.Dispatcher.BeginInvoke(() =>
        {
            Attackers.Clear();
            foreach (var a in tracker.GetAttackersSortedByDamage())
                Attackers.Add(a);
        });
    }

    [RelayCommand]
    private void OpenZKillboard(string name)
    {
        var url = $"https://zkillboard.com/search/{Uri.EscapeDataString(name)}/";
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    }
}
