namespace PaleyEngine.Blazor.Models;

/// <summary>
/// Represents a saved Snapshot's definition, metadata
/// and selection count, excluding its compressed bitmap.
/// </summary>
public sealed record StoredSnapshotInfo(
    Guid Id,
    string Name,
    string Definition,
    string? Notes,
    DateTime CreatedAt,
    StorageUserDefinition CreatedBy,
    DateTime ModifiedAt,
    StorageUserDefinition ModifiedBy,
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