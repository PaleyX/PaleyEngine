using PaleyEngine.Blazor.Tools;

namespace PaleyEngine.Blazor.Models;

/// <summary>
/// Represents a Designer canvas containing nested logic nodes
/// and leaf nodes such as Attributes and Libraries.
///
/// All leaf types share the same storage, positioning and
/// traversal infrastructure.
/// </summary>
public sealed class DesignCanvas
{
    private readonly List<LogicNode> _logicNodes = [];
    private readonly List<LeafNode> _leaves = [];

    public IReadOnlyList<LogicNode> LogicNodes => _logicNodes;

    /// <summary>
    /// All leaf nodes belonging directly to this canvas.
    /// </summary>
    public IReadOnlyList<LeafNode> Leaves => _leaves;

    /// <summary>
    /// Compatibility property for existing Attribute consumers.
    /// This will be removed once callers use Leaves.
    /// </summary>
    public IEnumerable<AttributeNode> Attributes =>
        _leaves.OfType<AttributeNode>();

    /// <summary>
    /// All nodes belonging directly to this canvas.
    /// </summary>
    public IEnumerable<ILogicNode> Nodes =>
        _logicNodes
            .Cast<ILogicNode>()
            .Concat(_leaves);

    /// <summary>
    /// Adds a leaf node to this canvas.
    /// </summary>
    public void AddLeaf(LeafNode leaf)
    {
        ArgumentNullException.ThrowIfNull(leaf);

        _leaves.Add(leaf);
    }

    /// <summary>
    /// Removes a leaf node by its canvas node identifier.
    /// Searches nested canvases recursively.
    /// </summary>
    public bool RemoveLeaf(Guid id)
    {
        var leaf = _leaves.FirstOrDefault(
            item => item.Id == id);

        if (leaf is not null)
        {
            _leaves.Remove(leaf);
            return true;
        }

        foreach (var node in _logicNodes)
        {
            if (node.Canvas.RemoveLeaf(id))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Adds an Attribute to this canvas.
    /// Retained for compatibility with existing callers.
    /// </summary>
    public void AddAttribute(AttributeNode attribute)
    {
        AddLeaf(attribute);
    }

    /// <summary>
    /// Removes an Attribute from this canvas or a nested canvas.
    /// </summary>
    public bool RemoveAttribute(Guid id)
    {
        // Ensure that this operation only removes Attributes.
        if (Find<AttributeNode>(id) is null)
        {
            return false;
        }

        return RemoveLeaf(id);
    }

    /// <summary>
    /// Adds a nested logic node to this canvas.
    /// </summary>
    public void AddNode(LogicNode node)
    {
        _logicNodes.Add(node);
    }

    /// <summary>
    /// Extracts a logic node without changing its contents.
    /// </summary>
    public LogicNode? ExtractNode(Guid id)
    {
        return Extract<LogicNode>(id);
    }

    public int NodeCount => _logicNodes.Count;

    /// <summary>
    /// Highest Z-index among all descendant nodes.
    /// </summary>
    public int MaxZIndex =>
        this.DescendantNodes()
            .Select(node => node.ZIndex)
            .DefaultIfEmpty(0)
            .Max();

    /// <summary>
    /// Removes a logic node from this canvas or nested canvases.
    /// </summary>
    public bool RemoveNode(Guid id)
    {
        var node = _logicNodes.FirstOrDefault(
            item => item.Id == id);

        if (node is not null)
        {
            _logicNodes.Remove(node);
            return true;
        }

        foreach (var child in _logicNodes)
        {
            if (child.Canvas.RemoveNode(id))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Finds the canvas containing an Attribute.
    /// </summary>
    public DesignCanvas? FindAttributeCanvas(Guid attributeId)
    {
        return FindCanvas<AttributeNode>(attributeId);
    }

    /// <summary>
    /// Extracts an Attribute from its containing canvas.
    /// </summary>
    public AttributeNode? ExtractAttribute(Guid id)
    {
        return Extract<AttributeNode>(id);
    }

    /// <summary>
    /// Finds a node by its canvas identifier.
    /// </summary>
    public ILogicNode? Find(Guid id)
    {
        return this.DescendantNodes()
            .FirstOrDefault(node => node.Id == id);
    }

    /// <summary>
    /// Finds a node of the specified type.
    /// </summary>
    public T? Find<T>(Guid id)
        where T : class, ILogicNode
    {
        return Find(id) as T;
    }

    /// <summary>
    /// Extracts a node of the specified type from its canvas.
    /// </summary>
    public T? Extract<T>(Guid id)
        where T : class, ILogicNode
    {
        var node = Find<T>(id);

        if (node is null)
        {
            return null;
        }

        Remove(id);

        return node;
    }

    /// <summary>
    /// Finds the canvas containing a node of the specified type.
    /// </summary>
    public DesignCanvas? FindCanvas<T>(Guid id)
        where T : class, ILogicNode
    {
        return Find<T>(id) is null
            ? null
            : this.FindCanvas(id);
    }

    /// <summary>
    /// Removes a node of any supported type.
    /// </summary>
    public bool Remove(Guid id)
    {
        return RemoveNode(id) || RemoveLeaf(id);
    }
}