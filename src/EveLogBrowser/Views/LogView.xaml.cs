// src/EveLogBrowser/Views/LogView.xaml.cs
using System.Windows.Controls;

namespace EveLogBrowser.Views;

public partial class LogView : UserControl
{
    private bool _autoScroll = true;

    public LogView() => InitializeComponent();

    private void Scroller_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (e.ExtentHeightChange == 0)
        {
            _autoScroll = Scroller.VerticalOffset >= Scroller.ScrollableHeight - 2;
        }
        else if (_autoScroll)
        {
            Scroller.ScrollToEnd();
        }
    }
}
