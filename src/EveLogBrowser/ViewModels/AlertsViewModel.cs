// src/EveLogBrowser/ViewModels/AlertsViewModel.cs
using System.Collections.ObjectModel;
using System.Windows;
using EveLogBrowser.Models;
using EveLogBrowser.Services;

namespace EveLogBrowser.ViewModels;

public class AlertsViewModel
{
    public ObservableCollection<NotificationLine> Alerts { get; } = new();

    public event EventHandler<NotificationLine>? ToastRequested;

    public AlertsViewModel(NotificationService notificationService)
    {
        notificationService.AlertRaised += (_, notification) =>
        {
            Application.Current.Dispatcher.BeginInvoke(() =>
            {
                Alerts.Insert(0, notification);
                ToastRequested?.Invoke(this, notification);
            });
        };
    }
}
