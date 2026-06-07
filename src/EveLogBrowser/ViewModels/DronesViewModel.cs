// src/EveLogBrowser/ViewModels/DronesViewModel.cs
using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using EveLogBrowser.Models;
using EveLogBrowser.Services;

namespace EveLogBrowser.ViewModels;

public partial class DronesViewModel : ObservableObject
{
    private readonly Dictionary<string, DroneTrack> _tracks =
        new(StringComparer.OrdinalIgnoreCase);

    public ObservableCollection<DroneTrack> Drones { get; } = new();

    public DronesViewModel(ClientManager clientManager)
    {
        clientManager.ClientAdded += (_, tracker) => AttachTracker(tracker);
        foreach (var tracker in clientManager.GetAllTrackers())
            AttachTracker(tracker);
    }

    private void AttachTracker(CombatTracker tracker)
    {
        tracker.TakenHit   += (_, p) => Application.Current.Dispatcher.BeginInvoke(() => OnTakenHit(p));
        tracker.SessionReset += (_, _) => Application.Current.Dispatcher.BeginInvoke(ClearAll);
    }

    private void OnTakenHit(DamageChartPoint p)
    {
        // Drone type is in the weapon field (e.g. "Acolyte I"), not the attacker (pilot name)
        if (string.IsNullOrEmpty(p.WeaponName)) return;
        if (!App.DroneDatabase.IsDrone(p.WeaponName)) return;

        if (!_tracks.TryGetValue(p.WeaponName, out var track))
        {
            track = new DroneTrack(p.WeaponName);
            _tracks[p.WeaponName] = track;
            Drones.Add(track);
        }

        track.AddHit(p.Timestamp, p.Amount);
    }

    private void ClearAll()
    {
        _tracks.Clear();
        Drones.Clear();
    }
}
