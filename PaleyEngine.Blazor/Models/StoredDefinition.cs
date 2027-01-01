namespace PaleyEngine.Blazor.Models;

/// <summary>
/// Represents a saved Library or Snapshot definition and
/// its metadata, excluding any stored bitmap data.
/// </summary>
public sealed record StoredDefinition(
    Guid Id,
    string Name,
    string Definition,
    string? Notes,
    DateTime CreatedAt,
    StorageUserDefinition CreatedBy,
    DateTime ModifiedAt,
    StorageUserDefinition ModifiedBy);
