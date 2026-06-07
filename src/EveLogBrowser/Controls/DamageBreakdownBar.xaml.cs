using System.Windows;
using System.Windows.Controls;

namespace EveLogBrowser.Controls;

public partial class DamageBreakdownBar : UserControl
{
    public static readonly DependencyProperty EMProperty =
        DependencyProperty.Register(nameof(EM), typeof(int), typeof(DamageBreakdownBar),
            new PropertyMetadata(0, OnValuesChanged));
    public static readonly DependencyProperty ThermalProperty =
        DependencyProperty.Register(nameof(Thermal), typeof(int), typeof(DamageBreakdownBar),
            new PropertyMetadata(0, OnValuesChanged));
    public static readonly DependencyProperty KineticProperty =
        DependencyProperty.Register(nameof(Kinetic), typeof(int), typeof(DamageBreakdownBar),
            new PropertyMetadata(0, OnValuesChanged));
    public static readonly DependencyProperty ExplosiveProperty =
        DependencyProperty.Register(nameof(Explosive), typeof(int), typeof(DamageBreakdownBar),
            new PropertyMetadata(0, OnValuesChanged));
    public static readonly DependencyProperty UnknownProperty =
        DependencyProperty.Register(nameof(Unknown), typeof(int), typeof(DamageBreakdownBar),
            new PropertyMetadata(0, OnValuesChanged));

    public static readonly DependencyProperty EMProportionProperty =
        DependencyProperty.Register(nameof(EMProportion), typeof(GridLength), typeof(DamageBreakdownBar),
            new PropertyMetadata(new GridLength(0, GridUnitType.Star)));
    public static readonly DependencyProperty ThermalProportionProperty =
        DependencyProperty.Register(nameof(ThermalProportion), typeof(GridLength), typeof(DamageBreakdownBar),
            new PropertyMetadata(new GridLength(0, GridUnitType.Star)));
    public static readonly DependencyProperty KineticProportionProperty =
        DependencyProperty.Register(nameof(KineticProportion), typeof(GridLength), typeof(DamageBreakdownBar),
            new PropertyMetadata(new GridLength(0, GridUnitType.Star)));
    public static readonly DependencyProperty ExplosiveProportionProperty =
        DependencyProperty.Register(nameof(ExplosiveProportion), typeof(GridLength), typeof(DamageBreakdownBar),
            new PropertyMetadata(new GridLength(0, GridUnitType.Star)));
    public static readonly DependencyProperty UnknownProportionProperty =
        DependencyProperty.Register(nameof(UnknownProportion), typeof(GridLength), typeof(DamageBreakdownBar),
            new PropertyMetadata(new GridLength(1, GridUnitType.Star)));

    public static readonly DependencyProperty EMLabelProperty =
        DependencyProperty.Register(nameof(EMLabel), typeof(string), typeof(DamageBreakdownBar), new PropertyMetadata(""));
    public static readonly DependencyProperty ThermalLabelProperty =
        DependencyProperty.Register(nameof(ThermalLabel), typeof(string), typeof(DamageBreakdownBar), new PropertyMetadata(""));
    public static readonly DependencyProperty KineticLabelProperty =
        DependencyProperty.Register(nameof(KineticLabel), typeof(string), typeof(DamageBreakdownBar), new PropertyMetadata(""));
    public static readonly DependencyProperty ExplosiveLabelProperty =
        DependencyProperty.Register(nameof(ExplosiveLabel), typeof(string), typeof(DamageBreakdownBar), new PropertyMetadata(""));

    public int EM        { get => (int)GetValue(EMProperty);        set => SetValue(EMProperty, value); }
    public int Thermal   { get => (int)GetValue(ThermalProperty);   set => SetValue(ThermalProperty, value); }
    public int Kinetic   { get => (int)GetValue(KineticProperty);   set => SetValue(KineticProperty, value); }
    public int Explosive { get => (int)GetValue(ExplosiveProperty); set => SetValue(ExplosiveProperty, value); }
    public int Unknown   { get => (int)GetValue(UnknownProperty);   set => SetValue(UnknownProperty, value); }

    public GridLength EMProportion        { get => (GridLength)GetValue(EMProportionProperty);        private set => SetValue(EMProportionProperty, value); }
    public GridLength ThermalProportion   { get => (GridLength)GetValue(ThermalProportionProperty);   private set => SetValue(ThermalProportionProperty, value); }
    public GridLength KineticProportion   { get => (GridLength)GetValue(KineticProportionProperty);   private set => SetValue(KineticProportionProperty, value); }
    public GridLength ExplosiveProportion { get => (GridLength)GetValue(ExplosiveProportionProperty); private set => SetValue(ExplosiveProportionProperty, value); }
    public GridLength UnknownProportion   { get => (GridLength)GetValue(UnknownProportionProperty);   private set => SetValue(UnknownProportionProperty, value); }
    public string EMLabel        { get => (string)GetValue(EMLabelProperty);        private set => SetValue(EMLabelProperty, value); }
    public string ThermalLabel   { get => (string)GetValue(ThermalLabelProperty);   private set => SetValue(ThermalLabelProperty, value); }
    public string KineticLabel   { get => (string)GetValue(KineticLabelProperty);   private set => SetValue(KineticLabelProperty, value); }
    public string ExplosiveLabel { get => (string)GetValue(ExplosiveLabelProperty); private set => SetValue(ExplosiveLabelProperty, value); }

    public DamageBreakdownBar() => InitializeComponent();

    private static void OnValuesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((DamageBreakdownBar)d).Recalculate();

    private void Recalculate()
    {
        var total = EM + Thermal + Kinetic + Explosive + Unknown;
        if (total == 0)
        {
            EMProportion = ThermalProportion = KineticProportion = ExplosiveProportion
                = new GridLength(0, GridUnitType.Star);
            UnknownProportion = new GridLength(1, GridUnitType.Star);
            EMLabel = ThermalLabel = KineticLabel = ExplosiveLabel = "";
            return;
        }
        EMProportion        = new GridLength(EM,        GridUnitType.Star);
        ThermalProportion   = new GridLength(Thermal,   GridUnitType.Star);
        KineticProportion   = new GridLength(Kinetic,   GridUnitType.Star);
        ExplosiveProportion = new GridLength(Explosive, GridUnitType.Star);
        UnknownProportion   = new GridLength(Unknown,   GridUnitType.Star);
        EMLabel        = EM > 0        ? $"EM {EM * 100 / total}%"        : "";
        ThermalLabel   = Thermal > 0   ? $"Th {Thermal * 100 / total}%"   : "";
        KineticLabel   = Kinetic > 0   ? $"Ki {Kinetic * 100 / total}%"   : "";
        ExplosiveLabel = Explosive > 0 ? $"Ex {Explosive * 100 / total}%" : "";
    }
}
