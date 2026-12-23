namespace PaleyEngine.Blazor.Models;

/// <summary>
/// Represents one of the supported node types in the Designer.
///
/// Exhaustive pattern matching ensures that consumers handle
/// every supported node type.
/// </summary>
public union DesignerNode(
    LogicNode,
    AttributeNode,
    LibraryNode);