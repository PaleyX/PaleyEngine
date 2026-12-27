namespace PaleyEngine.Blazor.Models;

/// <summary>
/// Lightweight metadata describing a saved Library or Snapshot.
/// Used for listing and sorting without retrieving XML or bitmaps.
/// </summary>
public sealed record StoredItemSummary(
    Guid Id,
    string Name,
    DateTime ModifiedAt,
    StorageUserDefinition ModifiedBy);

/// <summary>
/// Identifies the creator or last editor of a stored object.
/// </summary>
public sealed record StorageUserDefinition(
    string Id,
    string DisplayName);