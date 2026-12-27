namespace PaleyEngine.StorageManager;

/// <summary>
/// Represents a stored query definition and its metadata.
///
/// Shared by Libraries and Snapshots when retrieving
/// definitions without Snapshot bitmap data.
/// </summary>
public sealed record StoredDefinition(
    Guid Id,
    string Name,
    string Definition,
    string? Notes,
    DateTime CreatedAt,
    StorageUser CreatedBy,
    DateTime ModifiedAt,
    StorageUser ModifiedBy);