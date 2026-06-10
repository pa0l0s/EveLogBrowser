// src/EveLogBrowser/Models/LogLine.cs
namespace EveLogBrowser.Models;

public abstract record LogLine(DateTime Timestamp);

public record DamageDealtLine(
    DateTime Timestamp,
    string WeaponName,
    string TargetName,
    int Amount,
    DamageType DamageType) : LogLine(Timestamp);

public record DamageTakenLine(
    DateTime Timestamp,
    string AttackerName,
    string WeaponName,
    int Amount,
    DamageType DamageType) : LogLine(Timestamp);

public record EwarLine(
    DateTime Timestamp,
    string PilotName,
    string EwarType) : LogLine(Timestamp);

public enum LogiType { Shield, Armor, Capacitor }

public record LogiLine(
    DateTime Timestamp,
    string PilotName,
    string ModuleName,
    int Amount,
    LogiType LogiType) : LogLine(Timestamp);

public record SystemChangeLine(
    DateTime Timestamp,
    string SystemName) : LogLine(Timestamp);

public record LoginLine(
    DateTime Timestamp,
    string CharacterName) : LogLine(Timestamp);

public record NotificationLine(
    DateTime Timestamp,
    string Message) : LogLine(Timestamp);
