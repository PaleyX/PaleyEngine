using PaleyEngine.Blazor.Tools;

namespace PaleyEngine.Blazor.Models;

public sealed class DesignCanvas
{
    private readonly List<LogicNode> _logicNodes = [];
    private readonly List<AttributeNode> _attributes = [];

    public IReadOnlyList<LogicNode> LogicNodes => _logicNodes;
    public IReadOnlyList<AttributeNode> Attributes => _attributes;

    public IEnumerable<ILogicNode> Nodes =>
        _logicNodes
            .Cast<ILogicNode>()
            .Concat(_attributes);

    public void AddAttribute(AttributeNode attribute)
    {
        _attributes.Add(attribute);
    }

    public bool RemoveAttribute(Guid id)
    {
        return RemoveAttribute(
            _attributes,
            _logicNodes,
            id);
    }

    public void AddNode(LogicNode node)
    {
        _logicNodes.Add(node);
    }

    public LogicNode? ExtractNode(Guid id)
    {
        return Extract<LogicNode>(id);
    }

    public int NodeCount =>
        _logicNodes.Count;

    public int AttributeCount =>
        _attributes.Count;
    public int MaxZIndex =>
        this.DescendantNodes()
            .Select(n => n.ZIndex)
            .DefaultIfEmpty(0)
            .Max();

    public bool RemoveNode(Guid id)
    {
        var node = this.FindNode(id);

        if (node is null)
        {
            return false;
        }

        return RemoveNode(
            _logicNodes,
            id);
    }

    public DesignCanvas? FindAttributeCanvas(Guid attributeId)
    {
        return FindCanvas<AttributeNode>(attributeId);
    }

    public AttributeNode? ExtractAttribute(Guid id)
    {
        return Extract<AttributeNode>(id);
    }

    private bool RemoveNode(
        List<LogicNode> nodes,
        Guid id)
    {
        var node =
            nodes.FirstOrDefault(n => n.Id == id);

        if (node is not null)
        {
            nodes.Remove(node);
            return true;
        }

        foreach (var child in nodes)
        {
            if (RemoveNode(
                    child.Canvas._logicNodes,
                    id))
            {
                return true;
            }
        }

        return false;
    }

    private bool RemoveAttribute(
        List<AttributeNode> attributes,
        IEnumerable<LogicNode> nodes,
        Guid id)
    {
        var attribute =
            attributes.FirstOrDefault(a => a.Id == id);

        if (attribute is not null)
        {
            attributes.Remove(attribute);
            return true;
        }

        foreach (var node in nodes)
        {
            if (RemoveAttribute(
                    node.Canvas._attributes,
                    node.Canvas._logicNodes,
                    id))
            {
                return true;
            }
        }

        return false;
    }

    public ILogicNode? Find(Guid id)
    {
        return this.DescendantNodes()
            .FirstOrDefault(n => n.Id == id);
    }

    public T? Find<T>(Guid id) where T : class, ILogicNode
    {
        return Find(id) as T;
    }

    public T? Extract<T>(Guid id) where T : class, ILogicNode
    {
        var node = Find<T>(id);

        if (node is null)
        {
            return null;
        }

        Remove(id);

        return node;
    }

    public DesignCanvas? FindCanvas<T>(Guid id) where T : class, ILogicNode
    {
        return Find<T>(id) is null
            ? null
            : this.FindCanvas(id);
    }

    public bool Remove(Guid id)
    {
        return RemoveNode(id) || RemoveAttribute(id);
    }
}