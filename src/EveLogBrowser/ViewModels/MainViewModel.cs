// src/EveLogBrowser/ViewModels/MainViewModel.cs
using EveLogBrowser.Services;

namespace EveLogBrowser.ViewModels;

public class MainViewModel
{
    public TopStripViewModel TopStrip { get; }
    public CombatViewModel Combat { get; }
    public PilotsViewModel Pilots { get; }
    public DronesViewModel Drones { get; }
    public LogiViewModel Logi { get; }
    public LogViewModel Log { get; }
    public AlertsViewModel Alerts { get; }
    public SettingsViewModel Settings => App.Settings;

    public MainViewModel()
    {
        TopStrip = new TopStripViewModel(App.Settings);
        Combat   = new CombatViewModel(App.ClientManager);
        Pilots   = new PilotsViewModel(App.ClientManager);
        Drones   = new DronesViewModel(App.ClientManager);
        Logi     = new LogiViewModel(App.ClientManager);
        Log      = new LogViewModel();
        Alerts   = new AlertsViewModel(App.NotificationService);
        App.ClientManager.LineReceived += (_, line) => Log.AppendLine(line);
    }
}
