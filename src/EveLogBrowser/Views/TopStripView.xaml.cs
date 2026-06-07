// src/EveLogBrowser/Views/TopStripView.xaml.cs
using System.Windows;
using System.Windows.Controls;

namespace EveLogBrowser.Views;

public partial class TopStripView : UserControl
{
    public TopStripView() => InitializeComponent();

    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        => Window.GetWindow(this)!.WindowState = WindowState.Minimized;

    private void CloseButton_Click(object sender, RoutedEventArgs e)
        => Window.GetWindow(this)!.Close();
}
