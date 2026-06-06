// src/EveLogBrowser/Services/NotificationService.cs
using EveLogBrowser.Models;

namespace EveLogBrowser.Services;

public class NotificationService
{
    private static readonly HashSet<string> AlertKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "warp", "criminal", "suspect", "kill right", "session change",
        "capsuleer", "aggression", "timer", "jump"
    };

    public event EventHandler<NotificationLine>? AlertRaised;

    public void ProcessLine(LogLine line)
    {
        if (line is not NotificationLine notification) return;
        if (AlertKeywords.Any(k => notification.Message.Contains(k, StringComparison.OrdinalIgnoreCase)))
            AlertRaised?.Invoke(this, notification);
    }
}
