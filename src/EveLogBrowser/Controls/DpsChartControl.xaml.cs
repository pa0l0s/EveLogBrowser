using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using LiveChartsCore.Defaults;

namespace EveLogBrowser.Controls;

public partial class DpsChartControl : UserControl
{
    public static readonly DependencyProperty DealtBarsProperty =
        DependencyProperty.Register(nameof(DealtBars), typeof(ObservableCollection<DateTimePoint?>), typeof(DpsChartControl),
            new PropertyMetadata(null, OnSourceChanged));
    public static readonly DependencyProperty TakenBarsProperty =
        DependencyProperty.Register(nameof(TakenBars), typeof(ObservableCollection<DateTimePoint?>), typeof(DpsChartControl),
            new PropertyMetadata(null, OnSourceChanged));
    public static readonly DependencyProperty DealtAvgProperty =
        DependencyProperty.Register(nameof(DealtAvg), typeof(ObservableCollection<DateTimePoint?>), typeof(DpsChartControl),
            new PropertyMetadata(null, OnSourceChanged));
    public static readonly DependencyProperty TakenAvgProperty =
        DependencyProperty.Register(nameof(TakenAvg), typeof(ObservableCollection<DateTimePoint?>), typeof(DpsChartControl),
            new PropertyMetadata(null, OnSourceChanged));

    public ObservableCollection<DateTimePoint?>? DealtBars { get => (ObservableCollection<DateTimePoint?>?)GetValue(DealtBarsProperty); set => SetValue(DealtBarsProperty, value); }
    public ObservableCollection<DateTimePoint?>? TakenBars { get => (ObservableCollection<DateTimePoint?>?)GetValue(TakenBarsProperty); set => SetValue(TakenBarsProperty, value); }
    public ObservableCollection<DateTimePoint?>? DealtAvg  { get => (ObservableCollection<DateTimePoint?>?)GetValue(DealtAvgProperty);  set => SetValue(DealtAvgProperty, value); }
    public ObservableCollection<DateTimePoint?>? TakenAvg  { get => (ObservableCollection<DateTimePoint?>?)GetValue(TakenAvgProperty);  set => SetValue(TakenAvgProperty, value); }

    // Seconds scrolled back from live; 0 = live view
    private double _scrollOffsetSeconds;
    private bool _redrawPending;

    public DpsChartControl()
    {
        InitializeComponent();
        SizeChanged += (_, _) => RequestRedraw();
        MouseWheel  += OnMouseWheel;
    }

    private void OnMouseWheel(object sender, MouseWheelEventArgs e)
    {
        var step      = (double)App.Settings.ChartPeriodSeconds;
        var maxOffset = 60.0 * 60.0 - App.Settings.ChartWindowMinutes * 60.0; // 60 min history - view window
        _scrollOffsetSeconds = Math.Clamp(
            _scrollOffsetSeconds + (e.Delta > 0 ? -step : step),
            0, maxOffset);
        RequestRedraw();
        e.Handled = true;
    }

    private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (DpsChartControl)d;
        if (e.OldValue is INotifyCollectionChanged old) old.CollectionChanged -= ctrl.OnDataChanged;
        if (e.NewValue is INotifyCollectionChanged nw)  nw.CollectionChanged  += ctrl.OnDataChanged;
        ctrl.RequestRedraw();
    }

    private void OnDataChanged(object? sender, NotifyCollectionChangedEventArgs e) => RequestRedraw();

    // Coalesce multiple collection-change notifications (e.g. avg.Clear + n×Add) into one paint pass.
    private void RequestRedraw()
    {
        if (_redrawPending) return;
        _redrawPending = true;
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Render, () =>
        {
            _redrawPending = false;
            Redraw();
        });
    }

    private void Redraw()
    {
        ChartCanvas.Children.Clear();

        var w = ChartCanvas.ActualWidth;
        var h = ChartCanvas.ActualHeight;
        if (w <= 0 || h <= 0) return;

        // Reserve right edge for Y-axis labels
        const double yAxisW = 42.0;
        var chartW = w - yAxisW;
        if (chartW <= 0) return;

        var dealt = DealtBars;
        var taken = TakenBars;
        var dAvg  = DealtAvg;
        var tAvg  = TakenAvg;

        var windowSec   = App.Settings.ChartWindowMinutes * 60.0;
        var periodSec   = (double)App.Settings.ChartPeriodSeconds;
        var now         = DateTime.UtcNow;
        var windowEnd   = now   - TimeSpan.FromSeconds(_scrollOffsetSeconds);
        var windowStart = windowEnd - TimeSpan.FromSeconds(windowSec);

        // Y max — only consider bars/avg that fall within the current view window
        double maxVal = 1;
        void ScanMax(ObservableCollection<DateTimePoint?>? col)
        {
            if (col == null) return;
            foreach (var p in col)
            {
                if (p == null || p.DateTime < windowStart || p.DateTime > windowEnd) continue;
                if ((p.Value ?? 0) > maxVal) maxVal = p.Value!.Value;
            }
        }
        ScanMax(dealt); ScanMax(taken); ScanMax(dAvg); ScanMax(tAvg);

        var niceMax  = NiceMax(maxVal);
        var numSlots = (int)Math.Ceiling(windowSec / periodSec);
        var slotW    = chartW / numSlots;
        var barW     = Math.Max(1.0, slotW / 2.0 - 0.5);

        double ToX(DateTime dt) => (dt - windowStart).TotalSeconds / windowSec * chartW;
        double ToY(double val)  => h - val / niceMax * h * 0.92;

        // ── Y-axis grid lines + labels ────────────────────────────────────
        var gridBrush = new SolidColorBrush(Color.FromArgb(35, 200, 200, 200));
        var lblBrush  = new SolidColorBrush(Color.FromArgb(170, 140, 165, 195));
        var lblFont   = new FontFamily("Consolas");

        for (int i = 1; i <= 4; i++)
        {
            var frac = i / 4.0;
            var val  = niceMax * frac;
            var y    = h - frac * h * 0.92;

            ChartCanvas.Children.Add(new Line
            {
                X1 = 0, Y1 = y, X2 = chartW, Y2 = y,
                Stroke          = gridBrush,
                StrokeThickness = 1,
                StrokeDashArray = new DoubleCollection { 4, 4 },
            });

            var tb = new TextBlock
            {
                Text       = FormatDps(val),
                Foreground = lblBrush,
                FontFamily = lblFont,
                FontSize   = 9,
            };
            Canvas.SetLeft(tb, chartW + 3);
            Canvas.SetTop(tb, y - 7);
            ChartCanvas.Children.Add(tb);
        }

        // ── Dealt bars (left half of each slot) ──────────────────────────
        var dealtFill = new SolidColorBrush(Color.FromArgb(160, 210, 210, 210));
        if (dealt != null)
        {
            foreach (var p in dealt)
            {
                if (p == null || p.DateTime < windowStart || p.DateTime > windowEnd) continue;
                var x  = ToX(p.DateTime);
                var bh = (p.Value ?? 0) / niceMax * h * 0.92;
                if (bh < 1 || x + barW < 0 || x > chartW) continue;
                var rect = new Rectangle { Width = barW, Height = bh, Fill = dealtFill };
                Canvas.SetLeft(rect, x);
                Canvas.SetTop(rect, h - bh);
                ChartCanvas.Children.Add(rect);
            }
        }

        // ── Taken bars (right half of each slot) ─────────────────────────
        var takenFill = new SolidColorBrush(Color.FromArgb(160, 180, 40, 40));
        if (taken != null)
        {
            foreach (var p in taken)
            {
                if (p == null || p.DateTime < windowStart || p.DateTime > windowEnd) continue;
                var x  = ToX(p.DateTime);
                var bh = (p.Value ?? 0) / niceMax * h * 0.92;
                if (bh < 1 || x + slotW < 0 || x > chartW) continue;
                var rect = new Rectangle { Width = barW, Height = bh, Fill = takenFill };
                Canvas.SetLeft(rect, x + slotW / 2.0 + 0.5);
                Canvas.SetTop(rect, h - bh);
                ChartCanvas.Children.Add(rect);
            }
        }

        // ── Avg DPS lines (Catmull-Rom Bezier) ───────────────────────────
        DrawAvgLine(dAvg, windowStart, windowEnd, ToX, ToY, Color.FromRgb(230, 230, 230), 2.0);
        DrawAvgLine(tAvg, windowStart, windowEnd, ToX, ToY, Color.FromRgb(220,  70,  70), 2.0);

        // ── Scroll position indicator ─────────────────────────────────────
        if (_scrollOffsetSeconds > 0)
        {
            var tb = new TextBlock
            {
                Text       = $"◀  {FormatOffset(_scrollOffsetSeconds)}",
                Foreground = new SolidColorBrush(Color.FromArgb(210, 255, 200, 80)),
                FontFamily = lblFont,
                FontSize   = 11,
            };
            Canvas.SetLeft(tb, 6);
            Canvas.SetTop(tb, 4);
            ChartCanvas.Children.Add(tb);
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private static double NiceMax(double val)
    {
        double[] steps = { 50, 100, 150, 200, 300, 500, 750, 1000, 1500, 2000, 3000, 5000, 7500, 10000, 15000, 20000 };
        foreach (var s in steps) if (s >= val) return s;
        return Math.Ceiling(val / 1000.0) * 1000;
    }

    private static string FormatDps(double val) =>
        val >= 1000 ? $"{val / 1000:0.#}k" : $"{(int)val}";

    private static string FormatOffset(double seconds)
    {
        var ts = TimeSpan.FromSeconds(seconds);
        return ts.TotalMinutes >= 1
            ? $"{(int)ts.TotalMinutes}m {ts.Seconds:D2}s ago"
            : $"{(int)seconds}s ago";
    }

    private void DrawAvgLine(
        ObservableCollection<DateTimePoint?>? data,
        DateTime windowStart, DateTime windowEnd,
        Func<DateTime, double> toX, Func<double, double> toY,
        Color color, double thickness)
    {
        if (data == null || data.Count < 2) return;

        var pts = data
            .Where(p => p != null && p.DateTime >= windowStart && p.DateTime <= windowEnd)
            .Select(p => new Point(toX(p!.DateTime), toY(p.Value ?? 0)))
            .ToList();
        if (pts.Count < 2) return;

        var geo = new PathGeometry();
        var fig = new PathFigure { StartPoint = pts[0], IsClosed = false };

        for (int i = 0; i < pts.Count - 1; i++)
        {
            var p0 = i > 0 ? pts[i - 1] : pts[i];
            var p1 = pts[i];
            var p2 = pts[i + 1];
            var p3 = i + 2 < pts.Count ? pts[i + 2] : pts[i + 1];

            var c1 = new Point(
                Math.Clamp(p1.X + (p2.X - p0.X) / 6.0, p1.X, p2.X),
                p1.Y + (p2.Y - p0.Y) / 6.0);
            var c2 = new Point(
                Math.Clamp(p2.X - (p3.X - p1.X) / 6.0, p1.X, p2.X),
                p2.Y - (p3.Y - p1.Y) / 6.0);
            fig.Segments.Add(new BezierSegment(c1, c2, p2, isStroked: true));
        }

        geo.Figures.Add(fig);
        ChartCanvas.Children.Add(new System.Windows.Shapes.Path
        {
            Data               = geo,
            Stroke             = new SolidColorBrush(color),
            StrokeThickness    = thickness,
            StrokeLineJoin     = PenLineJoin.Round,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap   = PenLineCap.Round,
        });
    }
}
