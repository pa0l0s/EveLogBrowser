using CommunityToolkit.Mvvm.ComponentModel;

namespace EveLogBrowser.Models;

public partial class LogiRecord : ObservableObject
{
    public string PilotName { get; }

    [ObservableProperty] private int _shieldTotal;
    [ObservableProperty] private int _armorTotal;
    [ObservableProperty] private int _capTotal;

    public int Total => ShieldTotal + ArmorTotal + CapTotal;

    public LogiRecord(string pilotName) => PilotName = pilotName;

    public void AddAmount(LogiType type, int amount)
    {
        switch (type)
        {
            case LogiType.Shield:
                ShieldTotal += amount;
                break;
            case LogiType.Armor:
                ArmorTotal += amount;
                break;
            case LogiType.Capacitor:
                CapTotal += amount;
                break;
        }
        OnPropertyChanged(nameof(Total));
    }
}
