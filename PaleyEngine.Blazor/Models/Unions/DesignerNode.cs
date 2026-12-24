namespace PaleyEngine.Blazor.Models;

/// <summary>
/// Represents any supported node in the Designer.
///
/// A node is either a Logic node or one of the
/// supported leaf types.
/// </summary>
public union DesignerNode(
    LogicNode,
    DesignerLeaf);