using System.Text;
using System.Linq;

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

    public string ToDebugString()
    {
        var builder =
            new StringBuilder();

        AppendCanvas(
            builder,
            this,
            0,
            "ROOT");

        return builder.ToString();

        static void AppendCanvas(
            StringBuilder builder,
            DesignCanvas canvas,
            int level,
            string name)
        {
            var indent =
                new string(
                    ' ',
                    level * 4);

            builder.AppendLine(
                $"{indent}{name}");

            foreach (var attribute in canvas.Attributes)
            {
                builder.AppendLine(
                    $"{indent}    @{attribute.Name}");
            }

            foreach (var node in canvas.LogicNodes)
            {
                AppendCanvas(
                    builder,
                    node.Canvas,
                    level + 1,
                    node.Type);
            }
        }
    }


    //public LogicNode? ExtractNode(Guid id)
    //{
    //    var node =
    //        FindNode(id);

    //    if (node is null)
    //    {
    //        return null;
    //    }

    //    RemoveNode(id);

    //    return node;
    //}

    public LogicNode? ExtractNode(Guid id)
    {
        return Extract<LogicNode>(id);
    }

    public int NodeCount =>
        _logicNodes.Count;

    public int AttributeCount =>
        _attributes.Count;

    //public int MaxZIndex =>
    //    Descendants().Any()
    //        ? Descendants().Max(
    //            n => n.ZIndex)
    //        : 0;

    public int MaxZIndex =>
        DescendantNodes().Any()
            ? DescendantNodes().Max(
                n => n.ZIndex)
            : 0;

    public LogicNode? FindNode(Guid id)
    {
        //return FindNode(_logicNodes, id);
        return Find<LogicNode>(id);
    }

    //public AttributeNode? FindAttribute(Guid id)
    //{
    //    return FindAttribute(
    //        _attributes,
    //        _logicNodes,
    //        id);
    //}

    public AttributeNode? FindAttribute(Guid id)
    {
        return Find<AttributeNode>(id);
    }

    public IEnumerable<LogicNode> Descendants()
    {
        return Descendants(_logicNodes);
    }

    public IEnumerable<ILogicNode> DescendantNodes()
    {
        foreach (var node in Descendants())
        {
            yield return node;
        }

        foreach (var attribute in DescendantAttributes())
        {
            yield return attribute;
        }
    }

    public bool IsDescendant(LogicNode ancestor, Guid nodeId)
    {
        foreach (var child in ancestor.Canvas.LogicNodes)
        {
            if (child.Id == nodeId)
            {
                return true;
            }

            if (IsDescendant(child, nodeId))
            {
                return true;
            }
        }

        return false;
    }

    public bool RemoveNode(Guid id)
    {
        var node =
            FindNode(id);

        if (node is null)
        {
            return false;
        }

        return RemoveNode(
            _logicNodes,
            id);
    }

    //public DesignCanvas? FindAttributeCanvas(
    //    Guid attributeId)
    //{
    //    return FindAttributeCanvas(
    //        attributeId,
    //        this);
    //}

    public DesignCanvas? FindAttributeCanvas(Guid attributeId)
    {
        return FindCanvas<AttributeNode>(attributeId);
    }

    public int GetDepth(Guid nodeId)
    {
        return GetDepth(
            _logicNodes,
            nodeId,
            0);
    }

    //public AttributeNode? ExtractAttribute(
    //    Guid id)
    //{
    //    var attribute =
    //        FindAttribute(id);

    //    if (attribute is null)
    //    {
    //        return null;
    //    }

    //    RemoveAttribute(id);

    //    return attribute;
    //}

    public AttributeNode? ExtractAttribute(Guid id)
    {
        return Extract<AttributeNode>(id);
    }

    //private DesignCanvas? FindAttributeCanvas(
    //    Guid attributeId,
    //    DesignCanvas canvas)
    //{
    //    if (canvas.Attributes.Any(
    //            a => a.Id == attributeId))
    //    {
    //        return canvas;
    //    }

    //    foreach (var node in canvas.LogicNodes)
    //    {
    //        var owner =
    //            FindAttributeCanvas(
    //                attributeId,
    //                node.Canvas);

    //        if (owner is not null)
    //        {
    //            return owner;
    //        }
    //    }

    //    return null;
    //}

    private int GetDepth(
        IEnumerable<LogicNode> nodes,
        Guid nodeId,
        int depth)
    {
        foreach (var node in nodes)
        {
            if (node.Id == nodeId)
            {
                return depth;
            }

            var childDepth =
                GetDepth(
                    node.Canvas.LogicNodes,
                    nodeId,
                    depth + 1);

            if (childDepth >= 0)
            {
                return childDepth;
            }
        }

        return -1;
    }

    //private LogicNode? FindNode(
    //    IEnumerable<LogicNode> nodes,
    //    Guid id)
    //{
    //    foreach (var node in nodes)
    //    {
    //        if (node.Id == id)
    //        {
    //            return node;
    //        }

    //        var child =
    //            FindNode(
    //                node.Canvas.LogicNodes,
    //                id);

    //        if (child is not null)
    //        {
    //            return child;
    //        }
    //    }

    //    return null;
    //}

    private bool RemoveNode(
        List<LogicNode> nodes,
        Guid id)
    {
        var node =
            nodes.FirstOrDefault(
                n => n.Id == id);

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
            attributes.FirstOrDefault(
                a => a.Id == id);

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

    private IEnumerable<AttributeNode>
        DescendantAttributes()
    {
        return DescendantAttributes(this);
    }

    private IEnumerable<AttributeNode> DescendantAttributes(DesignCanvas canvas)
    {
        foreach (var attribute in canvas.Attributes)
        {
            yield return attribute;
        }

        foreach (var node in canvas.LogicNodes)
        {
            foreach (var child in DescendantAttributes(
                         node.Canvas))
            {
                yield return child;
            }
        }
    }

    private IEnumerable<LogicNode> Descendants(IEnumerable<LogicNode> nodes)
    {
        foreach (var node in nodes)
        {
            yield return node;

            foreach (var child in Descendants(node.Canvas.LogicNodes))
            {
                yield return child;
            }
        }
    }

    //private AttributeNode? FindAttribute(
    //    IEnumerable<AttributeNode> attributes,
    //    IEnumerable<LogicNode> nodes,
    //    Guid id)
    //{
    //    foreach (var attribute in attributes)
    //    {
    //        if (attribute.Id == id)
    //        {
    //            return attribute;
    //        }
    //    }

    //    foreach (var node in nodes)
    //    {
    //        var child =
    //            FindAttribute(
    //                node.Canvas._attributes,
    //                node.Canvas._logicNodes,
    //                id);

    //        if (child is not null)
    //        {
    //            return child;
    //        }
    //    }

    //    return null;
    //}

    public ILogicNode? Find(Guid id)
    {
        return DescendantNodes()
            .FirstOrDefault(
                n => n.Id == id);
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
            : FindCanvas(id);
    }

    public bool Remove(Guid id)
    {
        return RemoveNode(id) || RemoveAttribute(id);
    }

    public bool Contains(Guid id)
    {
        return Find(id) is not null;
    }

    public DesignCanvas? FindCanvas(Guid id)
    {
        return FindCanvas(id, this);
    }

    private DesignCanvas? FindCanvas(Guid id, DesignCanvas canvas)
    {
        if (canvas.Nodes.Any(
                n => n.Id == id))
        {
            return canvas;
        }

        foreach (var node in canvas.LogicNodes)
        {
            var owner =
                FindCanvas(
                    id,
                    node.Canvas);

            if (owner is not null)
            {
                return owner;
            }
        }

        return null;
    }

    public T? FindOwner<T>(Guid id) where T : class, ILogicNode
    {
        return Find<T>(id);
    }

    public DesignCanvas? FindOwnerCanvas(Guid id)
    {
        return FindCanvas(id);
    }
}