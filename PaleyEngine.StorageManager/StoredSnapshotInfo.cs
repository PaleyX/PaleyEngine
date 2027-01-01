namespace PaleyEngine.StorageManager;

/// <summary>
/// Represents a saved Snapshot's definition, metadata,
/// and historical selection count.
///
/// The compressed bitmap is deliberately excluded.
/// </summary>
public sealed record StoredSnapshotInfo(
    Guid Id,
    string Name,
    string Definition,
    string? Notes,
    DateTime CreatedAt,
    StorageUser CreatedBy,
    DateTime ModifiedAt,
    StorageUser ModifiedBy,
    long Count)
    : StoredDefinition(
        Id,
        Name,
        Definition,
        Notes,
        CreatedAt,
        CreatedBy,
        ModifiedAt,
        ModifiedBy);