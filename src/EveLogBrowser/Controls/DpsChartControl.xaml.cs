using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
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

    public DpsChartControl()
    {
        InitializeComponent();
        SizeChanged += (_, _) => Redraw();
    }

    private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (DpsChartControl)d;
        if (e.OldValue is INotifyCollectionChanged old) old.CollectionChanged -= ctrl.OnDataChanged;
        if (e.NewValue is INotifyCollectionChanged nw)  nw.CollectionChanged  += ctrl.OnDataChanged;
        ctrl.Redraw();
    }

    private void OnDataChanged(object? sender, NotifyCollectionChangedEventArgs e) => Redraw();

    private void Redraw()
    {
        ChartCanvas.Children.Clear();

        var w = ChartCanvas.ActualWidth;
        var h = ChartCanvas.ActualHeight;
        if (w <= 0 || h <= 0) return;

        var dealt = DealtBars;
        var taken = TakenBars;
        var dAvg  = DealtAvg;
        var tAvg  = TakenAvg;

        // Find Y max across all series
        double maxVal = 1; // prevent /0
        void ScanMax(ObservableCollection<DateTimePoint?>? col)
        {
            if (col == null) return;
            foreach (var p in col) if ((p?.Value ?? 0) > maxVal) maxVal = p!.Value!.Value;
        }
        ScanMax(dealt); ScanMax(taken); ScanMax(dAvg); ScanMax(tAvg);

        var windowSec   = App.Settings.ChartWindowMinutes * 60.0;
        var periodSec   = (double)App.Settings.ChartPeriodSeconds;
        var now         = DateTime.UtcNow;
        var windowStart = now - TimeSpan.FromSeconds(windowSec);

        var numSlots = (int)Math.Ceiling(windowSec / periodSec);
        var slotW    = w / numSlots;               // pixel width of one period slot
        var barW     = Math.Max(1.0, slotW / 2.0 - 0.5); // each bar = half slot minus 0.5px gap

        // X: bucket start time → canvas X pixel
        double ToX(DateTime dt) => (dt - windowStart).TotalSeconds / windowSec * w;
        // Y: damage value → canvas Y pixel (0.92 headroom so line fits above tallest bar)
        double ToY(double val)  => h - val / maxVal * h * 0.92;

        var dealtFill = new SolidColorBrush(Color.FromArgb(160, 210, 210, 210));
        var takenFill = new SolidColorBrush(Color.FromArgb(160, 180,  40,  40));

        // Dealt bars — left half of each period slot
        if (dealt != null)
        {
            foreach (var p in dealt)
            {
                if (p == null) continue;
                var x  = ToX(p.DateTime);
                var bh = (p.Value ?? 0) / maxVal * h * 0.92;
                if (bh < 1 || x + barW < 0 || x > w) continue;
                var rect = new Rectangle { Width = barW, Height = bh, Fill = dealtFill };
                Canvas.SetLeft(rect, x);
                Canvas.SetTop(rect, h - bh);
                ChartCanvas.Children.Add(rect);
            }
        }

        // Taken bars — right half of each period slot
        if (taken != null)
        {
            foreach (var p in taken)
            {
                if (p == null) continue;
                var x  = ToX(p.DateTime);
                var bh = (p.Value ?? 0) / maxVal * h * 0.92;
                if (bh < 1 || x + slotW < 0 || x > w) continue;
                var rect = new Rectangle { Width = barW, Height = bh, Fill = takenFill };
                Canvas.SetLeft(rect, x + slotW / 2.0 + 0.5);
                Canvas.SetTop(rect, h - bh);
                ChartCanvas.Children.Add(rect);
            }
        }

        // Smooth avg DPS lines (Catmull-Rom Bezier)
        DrawAvgLine(dAvg, ToX, ToY, Color.FromRgb(230, 230, 230), 2.0);
        DrawAvgLine(tAvg, ToX, ToY, Color.FromRgb(220,  70,  70), 2.0);
    }

    private void DrawAvgLine(
        ObservableCollection<DateTimePoint?>? data,
        Func<DateTime, double> toX, Func<double, double> toY,
        Color color, double thickness)
    {
        if (data == null || data.Count < 2) return;

        var pts = data
            .Where(p => p != null)
            .Select(p => new Point(toX(p!.DateTime), toY(p.Value ?? 0)))
            .ToList();
        if (pts.Count < 2) return;

        var geo = new PathGeometry();
        var fig = new PathFigure { StartPoint = pts[0], IsClosed = false };

        for (int i = 0; i < pts.Count - 1; i++)
        {
            // Catmull-Rom → cubic Bezier; clamp X so control points never cross
            // segment boundaries — large gaps between data points would otherwise
            // push the control point past the destination and create a visible loop.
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
            Data            = geo,
            Stroke          = new SolidColorBrush(color),
            StrokeThickness = thickness,
            StrokeLineJoin  = PenLineJoin.Round,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap   = PenLineCap.Round,
        });
    }
}
