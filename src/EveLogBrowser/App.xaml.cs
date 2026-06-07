// src/EveLogBrowser/App.xaml.cs
using System.Windows;
using EveLogBrowser.Services;
using EveLogBrowser.ViewModels;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;

namespace EveLogBrowser;

public partial class App : Application
{
    public static ClientManager ClientManager { get; private set; } = null!;
    public static NotificationService NotificationService { get; private set; } = null!;
    public static SettingsViewModel Settings { get; private set; } = null!;
    public static DroneDatabase DroneDatabase { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        LiveCharts.Configure(config => config
            .AddSkiaSharp()
            .AddDefaultMappers());

        Settings = new SettingsViewModel();
        Settings.Load();

        NotificationService = new NotificationService();
        ClientManager = new ClientManager();
        DroneDatabase = new DroneDatabase();
        DroneDatabase.LoadInBackground();

        // Wire notifications through ClientManager
        ClientManager.ClientAdded += (_, tracker) =>
        {
            tracker.SessionReset += (_, _) => { /* handled in ViewModels */ };
        };

        ClientManager.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        ClientManager.Dispose();
        base.OnExit(e);
    }
}
