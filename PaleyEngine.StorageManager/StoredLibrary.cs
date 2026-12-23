namespace PaleyEngine.StorageManager;

/// <summary>
/// Represents a library definition retrieved from persistent storage.
/// This is a storage model, independent of the query engine.
/// </summary>
public sealed record StoredLibrary(
    Guid Id,
    string Name,
    string Definition,
    string? Notes,
    DateTime CreatedAt,
    StorageUser CreatedBy,
    DateTime ModifiedAt,
    StorageUser ModifiedBy);