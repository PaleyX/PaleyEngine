using PaleyEngine.Blazor.Tools;

namespace PaleyEngine.Blazor.Models;

/// <summary>
/// Represents a Designer canvas containing nested logic nodes
/// and leaf nodes such as Attributes, Libraries and Snapshots.
///
/// All nodes are stored in one authoritative collection.
/// DesignCanvas owns mutation and recursive operations.
/// </summary>
public sealed class DesignCanvas
{
    private readonly DesignerNodeCollection _nodes = new();

    public IReadOnlyList<LogicNode> LogicNodes =>
        _nodes.LogicNodes;

    public IReadOnlyList<LeafNode> Leaves =>
        _nodes.Leaves;

    public IEnumerable<AttributeNode> Attributes =>
        _nodes.Attributes;

    /// <summary>
    /// Enumerates nodes in their original order:
    /// logic nodes first, followed by leaves.
    /// </summary>
    public IEnumerable<DesignerNode> DesignerNodes =>
        _nodes.Ordered;

    /// <summary>
    /// Temporary compatibility property for consumers that
    /// still use the DesignerLeaf union.
    ///
    /// Remove this once those consumers have been migrated
    /// to the flat DesignerNode union.
    /// </summary>
    public IReadOnlyList<DesignerLeaf> DesignerLeaves =>
        Leaves
            .Select(ToDesignerLeaf)
            .ToList();

    /// <summary>
    /// Converts a supported leaf node to its original union.
    /// </summary>
    private static DesignerLeaf ToDesignerLeaf(LeafNode leaf)
    {
        return leaf switch
        {
            AttributeNode attribute => attribute,
            LibraryNode library => library,
            SnapshotNode snapshot => snapshot,
            _ => throw new ArgumentOutOfRangeException(
                nameof(leaf),
                leaf,
                "Unsupported Designer leaf type.")
        };
    }

    /// <summary>
    /// Adds a leaf to this canvas.
    ///
    /// Retained temporarily for existing DesignerLeaf consumers.
    /// </summary>
    public void AddLeaf(DesignerLeaf leaf)
    {
        var node = leaf switch
        {
            AttributeNode attribute => (DesignerNode)attribute,
            LibraryNode library => (DesignerNode)library,
            SnapshotNode snapshot => (DesignerNode)snapshot,
        };

        _nodes.Add(node);
    }

    /// <summary>
    /// Removes a leaf from this canvas or a nested canvas.
    /// </summary>
    public bool RemoveLeaf(Guid id)
    {
        var leaf = Leaves.FirstOrDefault(
            item => item.Id == id);

        if (leaf is not null)
        {
            _nodes.Remove(ToDesignerNode(leaf));
            return true;
        }

        foreach (var node in LogicNodes)
        {
            if (node.Canvas.RemoveLeaf(id))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Extracts a leaf without changing its identity
    /// or type-specific properties.
    ///
    /// Returns DesignerLeaf temporarily for compatibility.
    /// </summary>
    public DesignerLeaf? ExtractLeaf(Guid id)
    {
        var leaf = Leaves.FirstOrDefault(
            item => item.Id == id);

        if (leaf is not null)
        {
            _nodes.Remove(ToDesignerNode(leaf));

            return ToDesignerLeaf(leaf);
        }

        foreach (var node in LogicNodes)
        {
            var extracted = node.Canvas.ExtractLeaf(id);

            if (extracted is not null)
            {
                return extracted;
            }
        }

        return null;
    }

    /// <summary>
    /// Converts a leaf into the flat DesignerNode union.
    /// </summary>
    private static DesignerNode ToDesignerNode(LeafNode leaf)
    {
        return leaf switch
        {
            AttributeNode attribute => attribute,
            LibraryNode library => library,
            SnapshotNode snapshot => snapshot,
            _ => throw new ArgumentOutOfRangeException(
                nameof(leaf),
                leaf,
                "Unsupported Designer leaf type.")
        };
    }

    /// <summary>
    /// Adds an Attribute to this canvas.
    /// </summary>
    public void AddAttribute(AttributeNode attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);

        _nodes.Add(attribute);
    }

    /// <summary>
    /// Removes an Attribute from this canvas
    /// or a nested canvas.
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

        _nodes.Add(node);
    }

    /// <summary>
    /// Extracts a logic node without changing its contents.
    /// </summary>
    public LogicNode? ExtractNode(Guid id)
    {
        return Extract<LogicNode>(id);
    }

    public int NodeCount =>
        LogicNodes.Count;

    /// <summary>
    /// Highest Z-index among all descendant nodes.
    /// </summary>
    public int MaxZIndex =>
        this.DescendantNodes()
            .Select(node => node.ZIndex)
            .DefaultIfEmpty(0)
            .Max();

    /// <summary>
    /// Removes a logic node from this canvas
    /// or a nested canvas.
    /// </summary>
    public bool RemoveNode(Guid id)
    {
        var node = LogicNodes.FirstOrDefault(
            item => item.Id == id);

        if (node is not null)
        {
            _nodes.Remove(node);
            return true;
        }

        foreach (var child in LogicNodes)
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
    /// Extracts a node of the specified type
    /// from its containing canvas.
    ///
    /// The original object is returned, preserving identity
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
    /// Finds the canvas containing a node
    /// of the specified type.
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