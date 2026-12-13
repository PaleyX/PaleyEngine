namespace PaleyEngine.Blazor.Models;

public sealed class DesignCanvas
{
    private readonly List<LogicNode> _logicNodes = [];

    public IReadOnlyList<LogicNode> LogicNodes =>
        _logicNodes;

    public void AddNode(LogicNode node)
    {
        _logicNodes.Add(node);
    }

    public LogicNode? ExtractNode(Guid id)
    {
        var node =
            FindNode(id);

        if (node is null)
        {
            return null;
        }

        RemoveNode(id);

        return node;
    }

    public int NodeCount =>
        _logicNodes.Count;

    public int MaxZIndex =>
        Descendants().Any()
            ? Descendants().Max(
                n => n.ZIndex)
            : 0;

    public LogicNode? FindNode(Guid id)
    {
        return FindNode(_logicNodes, id);
    }

    public IEnumerable<LogicNode> Descendants()
    {
        return Descendants(_logicNodes);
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

    private LogicNode? FindNode(
        IEnumerable<LogicNode> nodes,
        Guid id)
    {
        foreach (var node in nodes)
        {
            if (node.Id == id)
            {
                return node;
            }

            var child =
                FindNode(
                    node.Canvas.LogicNodes,
                    id);

            if (child is not null)
            {
                return child;
            }
        }

        return null;
    }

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
}