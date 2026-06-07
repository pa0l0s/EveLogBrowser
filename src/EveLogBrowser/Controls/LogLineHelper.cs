using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace EveLogBrowser.Controls;

public record LogSpan(string Text, Color? Color, bool Bold);

public static class LogLineHelper
{
    public static readonly DependencyProperty SpansProperty =
        DependencyProperty.RegisterAttached(
            "Spans", typeof(IEnumerable<LogSpan>), typeof(LogLineHelper),
            new PropertyMetadata(null, OnSpansChanged));

    public static void SetSpans(TextBlock tb, IEnumerable<LogSpan>? value) =>
        tb.SetValue(SpansProperty, value);

    public static IEnumerable<LogSpan>? GetSpans(TextBlock tb) =>
        (IEnumerable<LogSpan>?)tb.GetValue(SpansProperty);

    private static void OnSpansChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBlock tb) return;
        tb.Inlines.Clear();
        if (e.NewValue is not IEnumerable<LogSpan> spans) return;
        foreach (var span in spans)
        {
            var run = new Run(span.Text);
            if (span.Color.HasValue)
                run.Foreground = new SolidColorBrush(span.Color.Value);
            if (span.Bold)
                run.FontWeight = FontWeights.Bold;
            tb.Inlines.Add(run);
        }
    }
}
