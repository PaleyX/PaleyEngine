namespace PaleyEngine.Blazor.Models.Activities;

public sealed record ActivityEntry(
    DateTime Timestamp,
    string Message,
    ActivityType Type);