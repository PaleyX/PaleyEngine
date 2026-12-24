namespace PaleyEngine.Blazor.Models;

/// <summary>
/// Represents an Attribute available in the Explorer.
/// This is a definition, not a node placed on the Designer.
/// </summary>
public sealed record ExplorerAttribute(
    AttributeDefinition Definition);

/// <summary>
/// Represents a saved Library available in the Explorer.
/// This is a definition, not a node placed on the Designer.
/// </summary>
public sealed record ExplorerLibrary(
    LibraryDefinition Definition);

/// <summary>
/// An Explorer item can be either an Attribute or a Library.
///
/// C# 15 union types ensure that consumers handle every
/// supported item type when using exhaustive pattern matching.
/// </summary>
public union ExplorerItem(
    ExplorerAttribute,
    ExplorerLibrary);