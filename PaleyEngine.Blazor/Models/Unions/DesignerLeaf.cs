namespace PaleyEngine.Blazor.Models;

/// <summary>
/// Represents one of the supported leaf types in the Designer.
///
/// The closed union allows exhaustive pattern matching
/// when processing Attributes and Library references.
///
/// EntityNode can be added when saved counts are implemented.
/// </summary>
public union DesignerLeaf(
    AttributeNode,
    LibraryNode);