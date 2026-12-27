namespace PaleyEngine.StorageManager;

/// <summary>
/// Represents a Library or Snapshot in a listing.
/// Contains only the information needed for display and sorting.
/// </summary>
public sealed record StoredItemSummary(
    Guid Id,
    string Name,
    DateTime ModifiedAt,
    StorageUser ModifiedBy);