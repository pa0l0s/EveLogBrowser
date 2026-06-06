// src/EveLogBrowser/Views/SettingsPanel.xaml.cs
using System.Windows.Controls;

namespace EveLogBrowser.Views;

public partial class SettingsPanel : UserControl
{
    public SettingsPanel() => InitializeComponent();

    private void SaveButton_Click(object sender, System.Windows.RoutedEventArgs e)
        => App.Settings.Save();
}
