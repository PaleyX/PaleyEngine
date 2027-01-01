using PaleyEngine.Blazor.Models.Unions;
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
    /// Adds a supported leaf node to this canvas.
    ///
    /// The flat DesignerNode union remains the authoritative
    /// representation used for storage.
    /// </summary>
    public void AddLeaf(LeafNode leaf)
    {
        ArgumentNullException.ThrowIfNull(leaf);

        _nodes.Add(ToDesignerNode(leaf));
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

    /// <summary>
    /// Transfers all top-level nodes from another canvas into this one.
    ///
    /// Existing destination nodes are preserved.
    /// Transferred nodes retain their identities, properties and
    /// nested contents.
    ///
    /// The source canvas is empty after the transfer.
    /// </summary>
    public void AddContents(DesignCanvas source)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (ReferenceEquals(this, source))
        {
            throw new ArgumentException(
                "Cannot add a canvas to itself.",
                nameof(source));
        }

        // Snapshot the collections because extraction modifies them.
        foreach (var node in source.LogicNodes.ToList())
        {
            source.ExtractNode(node.Id);
            AddNode(node);
        }

        foreach (var leaf in source.Leaves.ToList())
        {
            source.RemoveLeaf(leaf.Id);
            AddLeaf(leaf);
        }
    }

    /// <summary>
    /// Replaces this canvas's contents with those of another canvas.
    ///
    /// The destination canvas instance is preserved, allowing
    /// existing references to it to remain valid.
    ///
    /// Existing destination nodes are removed.
    /// Source nodes are transferred without cloning, preserving
    /// their identities, properties and nested contents.
    ///
    /// The source canvas is empty after replacement.
    /// </summary>
    public void ReplaceContents(DesignCanvas source)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (ReferenceEquals(this, source))
        {
            throw new ArgumentException(
                "Cannot replace a canvas with itself.",
                nameof(source));
        }

        // Remove existing top-level logic nodes.
        foreach (var node in LogicNodes.ToList())
        {
            RemoveNode(node.Id);
        }

        // Remove existing top-level leaves.
        foreach (var leaf in Leaves.ToList())
        {
            RemoveLeaf(leaf.Id);
        }

        // Transfer the reconstructed contents.
        AddContents(source);
    }
}