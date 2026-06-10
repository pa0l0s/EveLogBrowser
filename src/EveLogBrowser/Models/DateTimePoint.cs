namespace EveLogBrowser.Models;

public class DateTimePoint
{
    public DateTime DateTime { get; }
    public double? Value { get; }
    public DateTimePoint(DateTime dateTime, double value) { DateTime = dateTime; Value = value; }
}
