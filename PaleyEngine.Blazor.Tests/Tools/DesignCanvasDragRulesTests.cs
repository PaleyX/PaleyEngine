using PaleyEngine.Blazor.Models;
using PaleyEngine.Blazor.Tools;

namespace PaleyEngine.Blazor.Tests.Tools;

public sealed class DesignCanvasDragRulesTests
{
    [Fact]
    public void CanDropNode_ShouldReturnTrue_ForRootCanvas()
    {
        var root = new DesignCanvas();

        var node =
            new LogicNode
            {
                Type = "AND"
            };

        root.AddNode(node);

        var result =
            DesignCanvasDragRules.CanDropNode(
                root,
                node,
                null);

        Assert.True(result);
    }

    [Fact]
    public void CanDropNode_ShouldReturnFalse_ForSelf()
    {
        var root = new DesignCanvas();

        var node =
            new LogicNode
            {
                Type = "AND"
            };

        root.AddNode(node);

        var result =
            DesignCanvasDragRules.CanDropNode(
                root,
                node,
                node);

        Assert.False(result);
    }

    [Fact]
    public void CanDropNode_ShouldReturnFalse_ForDirectChild()
    {
        var root = new DesignCanvas();

        var parent =
            new LogicNode
            {
                Type = "AND"
            };

        var child =
            new LogicNode
            {
                Type = "OR"
            };

        parent.Canvas.AddNode(child);

        root.AddNode(parent);

        var result =
            DesignCanvasDragRules.CanDropNode(
                root,
                parent,
                child);

        Assert.False(result);
    }

    [Fact]
    public void CanDropNode_ShouldReturnFalse_ForGrandChild()
    {
        var root = new DesignCanvas();

        var parent =
            new LogicNode
            {
                Type = "AND"
            };

        var child =
            new LogicNode
            {
                Type = "OR"
            };

        var grandChild =
            new LogicNode
            {
                Type = "NOT"
            };

        child.Canvas.AddNode(grandChild);

        parent.Canvas.AddNode(child);

        root.AddNode(parent);

        var result =
            DesignCanvasDragRules.CanDropNode(
                root,
                parent,
                grandChild);

        Assert.False(result);
    }

    [Fact]
    public void CanDropNode_ShouldReturnTrue_ForSibling()
    {
        var root = new DesignCanvas();

        var left =
            new LogicNode
            {
                Type = "AND"
            };

        var right =
            new LogicNode
            {
                Type = "OR"
            };

        root.AddNode(left);
        root.AddNode(right);

        var result =
            DesignCanvasDragRules.CanDropNode(
                root,
                left,
                right);

        Assert.True(result);
    }

    [Fact]
    public void CanDropNode_ShouldReturnTrue_ForUnrelatedNestedNode()
    {
        var root = new DesignCanvas();

        var left =
            new LogicNode
            {
                Type = "AND"
            };

        var right =
            new LogicNode
            {
                Type = "OR"
            };

        var nested =
            new LogicNode
            {
                Type = "NOT"
            };

        right.Canvas.AddNode(nested);

        root.AddNode(left);
        root.AddNode(right);

        var result =
            DesignCanvasDragRules.CanDropNode(
                root,
                left,
                nested);

        Assert.True(result);
    }
}