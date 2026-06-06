using System.Windows;
using EveLogBrowser.ViewModels;

namespace EveLogBrowser;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        var vm = new MainViewModel();
        DataContext = vm;

        vm.Alerts.ToastRequested += (_, notification) =>
            ToastHost.Show(notification, App.Settings.ToastDurationSeconds);
    }
}
