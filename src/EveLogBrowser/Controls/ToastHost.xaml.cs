// src/EveLogBrowser/Controls/ToastHost.xaml.cs
using System.Collections.ObjectModel;
using System.Windows.Controls;
using System.Windows.Threading;
using EveLogBrowser.Models;

namespace EveLogBrowser.Controls;

public partial class ToastHost : UserControl
{
    public ObservableCollection<NotificationLine> Toasts { get; } = new();
    private const int MaxToasts = 3;

    public ToastHost()
    {
        InitializeComponent();
        DataContext = this;
    }

    public void Show(NotificationLine notification, int durationSeconds)
    {
        if (!App.Settings.ShowToastNotifications) return;

        while (Toasts.Count >= MaxToasts)
            Toasts.RemoveAt(0);

        Toasts.Add(notification);

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(durationSeconds) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            Toasts.Remove(notification);
        };
        timer.Start();
    }
}
