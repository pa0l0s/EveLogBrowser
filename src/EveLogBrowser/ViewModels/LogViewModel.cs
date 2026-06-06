// src/EveLogBrowser/ViewModels/LogViewModel.cs
using System.Collections.ObjectModel;
using System.Windows;

namespace EveLogBrowser.ViewModels;

public class LogViewModel
{
    public ObservableCollection<string> Lines { get; } = new();

    public void AppendLine(string line)
    {
        Application.Current.Dispatcher.BeginInvoke(() =>
        {
            Lines.Add(line);
            while (Lines.Count > 2000) Lines.RemoveAt(0);
        });
    }
}
