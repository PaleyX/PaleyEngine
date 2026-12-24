using PaleyEngine.Blazor.Models;

namespace PaleyEngine.Blazor.Tools;

/// <summary>
/// Provides traversal and lookup operations for Designer canvases.
///
/// Logic nodes may contain nested canvases, while leaf nodes
/// (Attributes and Libraries) have no children.
/// </summary>
public static class DesignCanvasTraversal
{
    extension(DesignCanvas canvas)
    {
        /// <summary>
        /// Determines whether a logic node contains another
        /// logic node anywhere within its nested canvases.
        /// </summary>
        public bool IsDescendant(LogicNode ancestor, Guid nodeId)
        {
            return IsDescendant(ancestor, nodeId);
        }

        /// <summary>
        /// Finds a logic node by its canvas identifier.
        /// </summary>
        public LogicNode? FindNode(Guid id)
        {
            return canvas.Find<LogicNode>(id);
        }

        /// <summary>
        /// Finds an Attribute node by its canvas identifier.
        /// </summary>
        public AttributeNode? FindAttribute(Guid id)
        {
            return canvas.Find<AttributeNode>(id);
        }

        /// <summary>
        /// Enumerates all nested logic nodes.
        /// </summary>
        public IEnumerable<LogicNode> Descendants()
        {
            return Descendants(canvas.LogicNodes);
        }

        /// <summary>
        /// Enumerates all logic nodes and leaf nodes
        /// belonging to this canvas and its descendants.
        /// </summary>
        public IEnumerable<ILogicNode> DescendantNodes()
        {
            // Enumerate nested logic nodes.
            foreach (var node in Descendants(canvas))
            {
                yield return node;
            }

            // Enumerate Attributes and Libraries.
            foreach (var leaf in DescendantLeaves(canvas))
            {
                yield return leaf;
            }
        }

        /// <summary>
        /// Returns the nesting depth of a logic node.
        /// </summary>
        public int GetDepth(Guid nodeId)
        {
            return GetDepth(
                canvas.LogicNodes,
                nodeId,
                0);
        }

        /// <summary>
        /// Finds the canvas directly containing a node.
        /// </summary>
        public DesignCanvas? FindCanvas(Guid id)
        {
            if (canvas.LogicNodes.Any(node => node.Id == id) ||
                canvas.Leaves.Any(leaf => leaf.Id == id))
            {
                return canvas;
            }
            
            foreach (var node in canvas.LogicNodes)
            {
                var owner = FindCanvas(
                    node.Canvas,
                    id);

                if (owner is not null)
                {
                    return owner;
                }
            }

            return null;
        }
    }

    /// <summary>
    /// Determines whether a logic node contains another
    /// logic node anywhere within its descendants.
    /// </summary>
    public static bool IsDescendant(
        LogicNode ancestor,
        Guid nodeId)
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

    /// <summary>
    /// Recursively finds the nesting depth of a logic node.
    /// </summary>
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

            var childDepth = GetDepth(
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

    /// <summary>
    /// Enumerates all leaf nodes in this canvas and
    /// recursively through nested logic canvases.
    /// </summary>
    private static IEnumerable<LeafNode> DescendantLeaves(
        DesignCanvas canvas)
    {
        foreach (var leaf in canvas.Leaves)
        {
            yield return leaf;
        }

        foreach (var node in canvas.LogicNodes)
        {
            foreach (var child in DescendantLeaves(node.Canvas))
            {
                yield return child;
            }
        }
    }

    /// <summary>
    /// Recursively enumerates all logic nodes.
    /// </summary>
    private static IEnumerable<LogicNode> Descendants(
        IEnumerable<LogicNode> nodes)
    {
        foreach (var node in nodes)
        {
            yield return node;

            foreach (var child in Descendants(
                node.Canvas.LogicNodes))
            {
                yield return child;
            }
        }
    }
}