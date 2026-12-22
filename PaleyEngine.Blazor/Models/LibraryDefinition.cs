namespace PaleyEngine.Blazor.Models;

/// <summary>
/// Metadata describing a saved Library.
/// The XML definition is retrieved separately when needed.
/// </summary>
public sealed record LibraryDefinition(
    Guid Id,
    string Name,
    string? Notes,
    DateTime CreatedAt,
    StorageUserDefinition CreatedBy,
    DateTime ModifiedAt,
    StorageUserDefinition ModifiedBy);

/// <summary>
/// Identifies the creator or last editor of a stored object.
/// </summary>
public sealed record StorageUserDefinition(
    string Id,
    string DisplayName);