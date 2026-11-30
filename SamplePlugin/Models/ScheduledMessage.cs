using System;

namespace SamplePlugin.Models;

public class ScheduledMessage
{
    public TimeSpan Time { get; init; }
    public string RawText { get; init; } = string.Empty;
    public string CommandText => RawText.StartsWith("/") ? RawText : "/" + RawText;
    public string Id => $"{Time:hh\\:mm}|{RawText}"; // stable key for persistence
    public bool SentThisShift { get; set; }
}
