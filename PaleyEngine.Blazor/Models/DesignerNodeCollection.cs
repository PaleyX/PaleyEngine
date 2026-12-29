using PaleyEngine.Blazor.Models.Unions;

namespace PaleyEngine.Blazor.Models;

/// <summary>
/// Stores the nodes belonging directly to a Designer canvas.
///
/// This is the single authoritative collection of canvas nodes.
/// Consumers receive read-only views; DesignCanvas is responsible
/// for all additions, removals and recursive operations.
/// </summary>
public sealed class DesignerNodeCollection
{
    private readonly List<DesignerNode> _nodes = [];

    public IReadOnlyList<DesignerNode> All =>
        _nodes.AsReadOnly();

    public IReadOnlyList<LogicNode> LogicNodes =>
        _nodes
            .Select(node => node.Value)
            .OfType<LogicNode>()
            .ToList();

    public IReadOnlyList<LeafNode> Leaves =>
        _nodes
            .Select(node => node.Value)
            .OfType<LeafNode>()
            .ToList();

    public IEnumerable<AttributeNode> Attributes =>
        _nodes
            .Select(node => node.Value)
            .OfType<AttributeNode>();

    /// <summary>
    /// Preserves the original DesignerNodes enumeration order:
    /// logic nodes first, followed by leaves.
    ///
    /// This matters because ordinary query XML is not sorted.
    /// </summary>
    public IEnumerable<DesignerNode> Ordered =>
        _nodes.Where(node => node.Value is LogicNode)
            .Concat(_nodes.Where(node => node.Value is LeafNode));

    internal void Add(DesignerNode node)
    {
        _nodes.Add(node);
    }

    internal bool Remove(DesignerNode node)
    {
        return _nodes.Remove(node);
    }
}