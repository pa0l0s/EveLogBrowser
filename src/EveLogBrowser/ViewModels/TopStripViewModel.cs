// src/EveLogBrowser/ViewModels/TopStripViewModel.cs
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveLogBrowser.Services;

namespace EveLogBrowser.ViewModels;

public partial class TopStripViewModel : ObservableObject
{
    private readonly SettingsViewModel _settings;
    private CombatTracker? _activeTracker;
    private readonly System.Windows.Threading.DispatcherTimer _dpsTimer;

    public ObservableCollection<string> Characters { get; } = new();

    [ObservableProperty] private string? _selectedCharacter;
    [ObservableProperty] private string _currentSystem = "Unknown";
    [ObservableProperty] private int _dealtDps;
    [ObservableProperty] private int _takenDps;
    [ObservableProperty] private int _avgDealtDps;
    [ObservableProperty] private int _avgTakenDps;
    [ObservableProperty] private bool _settingsOpen;
    [ObservableProperty] private bool _logDirectoryMissing;

    public string DotlanUrl => $"https://evemaps.dotlan.net/system/{Uri.EscapeDataString(CurrentSystem)}";

    public TopStripViewModel(SettingsViewModel settings)
    {
        _settings = settings;
        _dpsTimer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _dpsTimer.Tick += OnDpsTick;
        _dpsTimer.Start();

        App.ClientManager.ClientAdded += (_, tracker) => AddCharacter(tracker.CharacterName);

        foreach (var tracker in App.ClientManager.GetAllTrackers())
            AddCharacter(tracker.CharacterName);

        LogDirectoryMissing = !App.ClientManager.LogDirectoryExists;
    }

    private void AddCharacter(string name)
    {
        Application.Current.Dispatcher.InvokeAsync(() =>
        {
            if (!Characters.Contains(name))
                Characters.Add(name);
            if (SelectedCharacter == null)
                SelectedCharacter = name;
        });
    }

    partial void OnSelectedCharacterChanged(string? value)
    {
        _activeTracker = value == null ? null
            : App.ClientManager.GetAllTrackers().FirstOrDefault(t => t.CharacterName == value);
        CurrentSystem = _activeTracker?.CurrentSystem ?? "Unknown";
    }

    private void OnDpsTick(object? sender, EventArgs e)
    {
        if (_activeTracker == null) return;
        DealtDps    = _activeTracker.GetRollingDealtDps();
        TakenDps    = _activeTracker.GetRollingTakenDps();
        AvgDealtDps = _activeTracker.GetAvgDealtDps();
        AvgTakenDps = _activeTracker.GetAvgTakenDps();
        CurrentSystem = _activeTracker.CurrentSystem;
    }

    [RelayCommand]
    private void OpenDotlan()
    {
        if (CurrentSystem == "Unknown") return;
        Process.Start(new ProcessStartInfo(DotlanUrl) { UseShellExecute = true });
    }

    [RelayCommand]
    private void ResetCounters()
    {
        _activeTracker?.Reset();
    }

    [RelayCommand]
    private void ToggleSettings() => SettingsOpen = !SettingsOpen;
}
