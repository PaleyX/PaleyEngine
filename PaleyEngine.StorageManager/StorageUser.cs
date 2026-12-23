namespace PaleyEngine.StorageManager;

/// <summary>
/// Identifies the user responsible for creating or modifying
/// an object managed by StorageManager.
/// </summary>
/// <param name="Id">
/// Stable user identifier supplied by the calling application.
/// </param>
/// <param name="DisplayName">
/// Human-readable name recorded for auditing purposes.
/// </param>
public record StorageUser(
    string Id,
    string DisplayName);