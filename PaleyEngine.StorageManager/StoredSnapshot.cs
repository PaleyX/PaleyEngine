namespace PaleyEngine.StorageManager;

/// <summary>
/// Represents a query Snapshot retrieved from persistent storage.
/// Contains the original Count XML and compressed permanent-URN bitmap.
/// This is a storage model, independent of the query engine.
/// </summary>
public sealed record StoredSnapshot(
    Guid Id,
    string Name,
    string Definition,
    byte[] Bitmap,
    string? Notes,
    DateTime CreatedAt,
    StorageUser CreatedBy,
    DateTime ModifiedAt,
    StorageUser ModifiedBy);