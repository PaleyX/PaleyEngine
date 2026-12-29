namespace PaleyEngine.Blazor.Models.Unions;

/// <summary>
/// Represents any supported node in the Designer.
///
/// The closed union provides compiler-enforced exhaustive
/// matching over all supported node types.
/// </summary>
public union DesignerNode(
    LogicNode,
    AttributeNode,
    LibraryNode,
    SnapshotNode);