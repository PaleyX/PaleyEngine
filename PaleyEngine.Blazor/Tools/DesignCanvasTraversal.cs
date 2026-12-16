using PaleyEngine.Blazor.Models;

namespace PaleyEngine.Blazor.Tools;

public static class DesignCanvasTraversal
{
    public static IEnumerable<LogicNode> Descendants(DesignCanvas canvas)
    {
        return Descendants(canvas.LogicNodes);
    }

    public static IEnumerable<ILogicNode> DescendantNodes(DesignCanvas canvas)
    {
        foreach (var node in Descendants(canvas))
        {
            yield return node;
        }

        foreach (var attribute in DescendantAttributes(canvas))
        {
            yield return attribute;
        }
    }

    public static int GetDepth(DesignCanvas canvas, Guid nodeId)
    {
        return GetDepth(
            canvas.LogicNodes,
            nodeId,
            0);
    }

    public static DesignCanvas? FindCanvas(DesignCanvas canvas, Guid id)
    {
        if (canvas.Nodes.Any(n => n.Id == id))
        {
            return canvas;
        }

        foreach (var node in canvas.LogicNodes)
        {
            var owner =
                FindCanvas(
                    node.Canvas,
                    id);

            if (owner is not null)
            {
                return owner;
            }
        }

        return null;
    }

    public static bool IsDescendant(LogicNode ancestor, Guid nodeId)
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

    private static int GetDepth(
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

    private static IEnumerable<AttributeNode> DescendantAttributes(DesignCanvas canvas)
    {
        foreach (var attribute in canvas.Attributes)
        {
            yield return attribute;
        }

        foreach (var node in canvas.LogicNodes)
        {
            foreach (var child in DescendantAttributes(node.Canvas))
            {
                yield return child;
            }
        }
    }

    private static IEnumerable<LogicNode> Descendants(IEnumerable<LogicNode> nodes)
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