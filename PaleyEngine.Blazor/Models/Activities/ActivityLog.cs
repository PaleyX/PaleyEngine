namespace PaleyEngine.Blazor.Models.Activities;

/// <summary>
/// Maintains the activity history for the current session.
///
/// This is application state, not structured diagnostic logging.
/// </summary>
public sealed class ActivityLog
{
    private readonly List<ActivityEntry> _entries = [];

    public IReadOnlyList<ActivityEntry> Entries =>
        _entries.AsReadOnly();

    public event Action? Changed;

    /// <summary>
    /// Records an activity and notifies interested components.
    /// </summary>
    public void Add(string message, ActivityType type = ActivityType.Information)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        _entries.Add(new ActivityEntry(
            DateTime.Now,
            message,
            type));

        Changed?.Invoke();
    }

    /// <summary>
    /// Clears the current activity history.
    /// </summary>
    public void Clear()
    {
        _entries.Clear();

        Changed?.Invoke();
    }
}