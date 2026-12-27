namespace PaleyEngine.Blazor.Models;

/// <summary>
/// Represents one of the supported leaf types in the Designer.
///
/// The closed union allows exhaustive pattern matching
/// when processing Attributes, Libraries and Snapshots.
/// </summary>
public union DesignerLeaf(
    AttributeNode,
    LibraryNode,
    SnapshotNode);
