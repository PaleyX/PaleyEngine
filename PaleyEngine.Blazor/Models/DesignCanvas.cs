using PaleyEngine.Blazor.Tools;

namespace PaleyEngine.Blazor.Models;

/// <summary>
/// Represents a Designer canvas containing nested logic nodes
/// and leaf nodes such as Attributes and Libraries.
///
/// Supported leaf types are defined by the DesignerLeaf union.
/// </summary>
public sealed class DesignCanvas
{
    private readonly List<LogicNode> _logicNodes = [];
    private readonly List<DesignerLeaf> _leaves = [];

    public IReadOnlyList<LogicNode> LogicNodes => _logicNodes;

    /// <summary>
    /// Returns the leaf nodes belonging directly to this canvas.
    ///
    /// The underlying collection uses DesignerLeaf to restrict
    /// the types that can be stored.
    ///
    /// For now, this property exposes LeafNode objects to
    /// preserve compatibility with existing Designer code.
    /// </summary>
    public IReadOnlyList<LeafNode> Leaves =>
        _leaves
            .Select(leaf => GetLeafNode(leaf))
            .ToList();

    /// <summary>
    /// Returns the Designer leaves as their original union types,
    /// preserving exhaustive pattern matching for consumers.
    /// </summary>
    public IReadOnlyList<DesignerLeaf> DesignerLeaves =>
        _leaves.AsReadOnly();

    /// <summary>
    /// Compatibility property for existing Attribute consumers.
    /// </summary>
    public IEnumerable<AttributeNode> Attributes =>
        _leaves
            .Select(leaf => leaf.Value)
            .OfType<AttributeNode>();

    /// <summary>
    /// Enumerates the supported Designer nodes belonging
    /// directly to this canvas.
    ///
    /// The DesignerNode union restricts the result to Logic
    /// nodes and the supported DesignerLeaf types.
    /// </summary>
    public IEnumerable<DesignerNode> DesignerNodes =>
        _logicNodes
            .Select(node => (DesignerNode)node)
            .Concat(
                _leaves.Select(leaf => (DesignerNode)leaf));


    /// <summary>
    /// Returns the underlying LeafNode from a DesignerLeaf union.
    ///
    /// Pattern matching is exhaustive because DesignerLeaf
    /// defines the complete set of supported leaf types.
    /// </summary>
    private static LeafNode GetLeafNode(DesignerLeaf leaf)
    {
        return leaf switch
        {
            AttributeNode attribute => attribute,
            LibraryNode library => library,
            SnapshotNode snapshot => snapshot,
        };
    }

    /// <summary>
    /// Adds an Attribute or Library to this canvas.
    /// </summary>
    public void AddLeaf(DesignerLeaf leaf)
    {
        _leaves.Add(leaf);
    }

    /// <summary>
    /// Removes a leaf node by its canvas node identifier.
    /// Searches nested canvases recursively.
    /// </summary>
    public bool RemoveLeaf(Guid id)
    {
        var index = _leaves.FindIndex(
            leaf => GetLeafNode(leaf).Id == id);

        if (index >= 0)
        {
            _leaves.RemoveAt(index);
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
    /// Extracts a leaf from this canvas or a nested canvas.
    ///
    /// Returns the original DesignerLeaf union, preserving
    /// the concrete node, its identity and its properties.
    /// </summary>
    public DesignerLeaf? ExtractLeaf(Guid id)
    {
        // Look for the leaf directly in this canvas.
        var index = _leaves.FindIndex(
            leaf => GetLeafNode(leaf).Id == id);

        if (index >= 0)
        {
            var leaf = _leaves[index];

            _leaves.RemoveAt(index);

            return leaf;
        }

        // Search nested logic canvases.
        foreach (var node in _logicNodes)
        {
            var leaf = node.Canvas.ExtractLeaf(id);

            if (leaf is not null)
            {
                return leaf;
            }
        }

        return null;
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
        ArgumentNullException.ThrowIfNull(node);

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
    ///
    /// The original object is returned, preserving its identity
    /// and all type-specific properties.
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