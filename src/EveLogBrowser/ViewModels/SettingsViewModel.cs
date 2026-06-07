// src/EveLogBrowser/ViewModels/SettingsViewModel.cs
using System.IO;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;

namespace EveLogBrowser.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "EveLogBrowser", "settings.json");

    [ObservableProperty] private bool _autoResetOnNewLogin = true;
    [ObservableProperty] private bool _showToastNotifications = true;
    [ObservableProperty] private int _toastDurationSeconds = 5;
    [ObservableProperty] private int _chartWindowMinutes = 3;
    [ObservableProperty] private int _chartPeriodSeconds = 3;
    [ObservableProperty] private bool _alwaysOnTop = false;
    [ObservableProperty] private double _windowOpacity = 1.0;

    public void Load()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return;
            var json = File.ReadAllText(SettingsPath);
            var dto = JsonSerializer.Deserialize<SettingsDto>(json);
            if (dto == null) return;
            AutoResetOnNewLogin    = dto.AutoResetOnNewLogin;
            ShowToastNotifications = dto.ShowToastNotifications;
            ToastDurationSeconds   = dto.ToastDurationSeconds;
            ChartWindowMinutes     = dto.ChartWindowMinutes;
            ChartPeriodSeconds     = dto.ChartPeriodSeconds;
            AlwaysOnTop            = dto.AlwaysOnTop;
            WindowOpacity          = dto.WindowOpacity;
        }
        catch (Exception) { /* Use defaults on any error */ }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            var json = JsonSerializer.Serialize(new SettingsDto(
                AutoResetOnNewLogin, ShowToastNotifications, ToastDurationSeconds,
                ChartWindowMinutes, ChartPeriodSeconds, AlwaysOnTop, WindowOpacity));
            File.WriteAllText(SettingsPath, json);
        }
        catch (Exception) { /* Ignore save failures */ }
    }

    private record SettingsDto(bool AutoResetOnNewLogin, bool ShowToastNotifications, int ToastDurationSeconds, int ChartWindowMinutes = 3, int ChartPeriodSeconds = 3, bool AlwaysOnTop = false, double WindowOpacity = 1.0);
}
