// src/EveLogBrowser/Models/DamageChartPoint.cs
namespace EveLogBrowser.Models;

public record DamageChartPoint(DateTime Timestamp, int Amount, DamageType Type, string AttackerName = "", string WeaponName = "");
