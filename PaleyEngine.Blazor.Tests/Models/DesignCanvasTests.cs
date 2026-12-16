using PaleyEngine.Blazor.Models;
using PaleyEngine.Blazor.Tools;

namespace PaleyEngine.Blazor.Tests.Models;

public sealed class DesignCanvasTests
{
    [Fact]
    public void AddNode_ShouldIncreaseNodeCount()
    {
        var canvas = new DesignCanvas();

        canvas.AddNode(
            new LogicNode
            {
                Type = "AND"
            });

        Assert.Equal(1, canvas.NodeCount);
    }

    [Fact]
    public void FindNode_ShouldReturnDirectChild()
    {
        var canvas = new DesignCanvas();

        var node = new LogicNode
        {
            Type = "AND"
        };

        canvas.AddNode(node);

        var result = canvas.FindNode(node.Id);

        Assert.Same(node, result);
    }

    [Fact]
    public void FindNode_ShouldReturnNestedChild()
    {
        var canvas = new DesignCanvas();

        var parent = new LogicNode
        {
            Type = "AND"
        };

        var child = new LogicNode
        {
            Type = "OR"
        };

        parent.Canvas.AddNode(child);

        canvas.AddNode(parent);

        var result =
            canvas.FindNode(child.Id);

        Assert.Same(child, result);
    }

    [Fact]
    public void FindNode_ShouldReturnNull_WhenNodeDoesNotExist()
    {
        var canvas = new DesignCanvas();

        var result =
            canvas.FindNode(Guid.NewGuid());

        Assert.Null(result);
    }

    [Fact]
    public void RemoveNode_ShouldRemoveDirectChild()
    {
        var canvas = new DesignCanvas();

        var node = new LogicNode();

        canvas.AddNode(node);

        var removed =
            canvas.RemoveNode(node.Id);

        Assert.True(removed);
        Assert.Null(canvas.FindNode(node.Id));
        Assert.Equal(0, canvas.NodeCount);
    }

    [Fact]
    public void RemoveNode_ShouldRemoveNestedChild()
    {
        var canvas = new DesignCanvas();

        var parent = new LogicNode();

        var child = new LogicNode();

        parent.Canvas.AddNode(child);

        canvas.AddNode(parent);

        var removed =
            canvas.RemoveNode(child.Id);

        Assert.True(removed);
        Assert.Null(canvas.FindNode(child.Id));
        Assert.NotNull(canvas.FindNode(parent.Id));
    }

    [Fact]
    public void RemoveNode_ShouldReturnFalse_WhenNodeDoesNotExist()
    {
        var canvas = new DesignCanvas();

        var removed =
            canvas.RemoveNode(Guid.NewGuid());

        Assert.False(removed);
    }

    [Fact]
    public void ExtractNode_ShouldReturnNode()
    {
        var canvas = new DesignCanvas();

        var node = new LogicNode();

        canvas.AddNode(node);

        var extracted =
            canvas.ExtractNode(node.Id);

        Assert.Same(node, extracted);
    }

    [Fact]
    public void ExtractNode_ShouldRemoveNodeFromTree()
    {
        var canvas = new DesignCanvas();

        var node = new LogicNode();

        canvas.AddNode(node);

        canvas.ExtractNode(node.Id);

        Assert.Null(
            canvas.FindNode(node.Id));
    }

    [Fact]
    public void ExtractNode_ShouldReturnNull_WhenNodeDoesNotExist()
    {
        var canvas = new DesignCanvas();

        var result =
            canvas.ExtractNode(Guid.NewGuid());

        Assert.Null(result);
    }

    [Fact]
    public void IsDescendant_ShouldReturnTrue_ForDirectChild()
    {
        var parent = new LogicNode();

        var child = new LogicNode();

        parent.Canvas.AddNode(child);

        var root = new DesignCanvas();

        Assert.True(
            root.IsDescendant(
                parent,
                child.Id));
    }

    [Fact]
    public void IsDescendant_ShouldReturnTrue_ForNestedChild()
    {
        var parent = new LogicNode();

        var child = new LogicNode();

        var grandChild =
            new LogicNode();

        child.Canvas.AddNode(grandChild);

        parent.Canvas.AddNode(child);

        var root = new DesignCanvas();

        Assert.True(
            root.IsDescendant(
                parent,
                grandChild.Id));
    }

    [Fact]
    public void IsDescendant_ShouldReturnFalse_ForUnrelatedNode()
    {
        var parent = new LogicNode();

        var unrelated =
            new LogicNode();

        var root = new DesignCanvas();

        Assert.False(
            root.IsDescendant(
                parent,
                unrelated.Id));
    }

    [Fact]
    public void Descendants_ShouldReturnAllNodes()
    {
        var canvas = new DesignCanvas();

        var andNode =
            new LogicNode();

        var orNode =
            new LogicNode();

        var notNode =
            new LogicNode();

        andNode.Canvas.AddNode(orNode);

        canvas.AddNode(andNode);
        canvas.AddNode(notNode);

        var nodes =
            canvas.Descendants()
                .ToList();

        Assert.Equal(3, nodes.Count);

        Assert.Contains(andNode, nodes);
        Assert.Contains(orNode, nodes);
        Assert.Contains(notNode, nodes);
    }

    [Fact]
    public void MaxZIndex_ShouldReturnHighestValueInTree()
    {
        var canvas = new DesignCanvas();

        var parent =
            new LogicNode
            {
                ZIndex = 10
            };

        var child =
            new LogicNode
            {
                ZIndex = 20
            };

        parent.Canvas.AddNode(child);

        canvas.AddNode(parent);

        Assert.Equal(
            20,
            canvas.MaxZIndex);
    }

    [Fact]
    public void GetDepth_ShouldReturnZero_ForRootNode()
    {
        var canvas = new DesignCanvas();

        var node =
            new LogicNode();

        canvas.AddNode(node);

        Assert.Equal(
            0,
            canvas.GetDepth(node.Id));
    }

    [Fact]
    public void GetDepth_ShouldReturnOne_ForChildNode()
    {
        var canvas = new DesignCanvas();

        var parent =
            new LogicNode();

        var child =
            new LogicNode();

        parent.Canvas.AddNode(child);

        canvas.AddNode(parent);

        Assert.Equal(
            1,
            canvas.GetDepth(child.Id));
    }

    [Fact]
    public void GetDepth_ShouldReturnTwo_ForGrandChildNode()
    {
        var canvas = new DesignCanvas();

        var parent =
            new LogicNode();

        var child =
            new LogicNode();

        var grandChild =
            new LogicNode();

        child.Canvas.AddNode(grandChild);
        parent.Canvas.AddNode(child);
        canvas.AddNode(parent);

        Assert.Equal(
            2,
            canvas.GetDepth(grandChild.Id));
    }

    [Fact]
    public void GetDepth_ShouldReturnMinusOne_WhenNodeDoesNotExist()
    {
        var canvas = new DesignCanvas();

        Assert.Equal(
            -1,
            canvas.GetDepth(Guid.NewGuid()));
    }

    [Fact]
    public void MaxZIndex_ShouldReturnHighestRootNodeZIndex()
    {
        var canvas = new DesignCanvas();

        canvas.AddNode(
            new LogicNode
            {
                ZIndex = 5
            });

        canvas.AddNode(
            new LogicNode
            {
                ZIndex = 20
            });

        canvas.AddNode(
            new LogicNode
            {
                ZIndex = 10
            });

        Assert.Equal(
            20,
            canvas.MaxZIndex);
    }

    [Fact]
    public void MaxZIndex_ShouldReturnZero_WhenCanvasIsEmpty()
    {
        var canvas = new DesignCanvas();

        Assert.Equal(
            0,
            canvas.MaxZIndex);
    }

    [Fact]
    public void RemoveAttribute_ShouldRemoveAttribute()
    {
        var canvas = new DesignCanvas();

        var attribute =
            new AttributeNode
            {
                Name = "Age"
            };

        canvas.AddAttribute(attribute);

        var removed =
            canvas.RemoveAttribute(attribute.Id);

        Assert.True(removed);
        Assert.Empty(canvas.Attributes);
    }

    [Fact]
    public void RemoveAttribute_ShouldReturnFalse_WhenAttributeDoesNotExist()
    {
        var canvas = new DesignCanvas();

        var removed =
            canvas.RemoveAttribute(
                Guid.NewGuid());

        Assert.False(removed);
    }

    [Fact]
    public void AddAttribute_ShouldAddAttributeToNestedCanvas()
    {
        var root = new DesignCanvas();

        var logicNode =
            new LogicNode
            {
                Type = "NOT"
            };

        root.AddNode(logicNode);

        logicNode.Canvas.AddAttribute(
            new AttributeNode
            {
                Name = "Age"
            });

        Assert.Single(
            logicNode.Canvas.Attributes);

        Assert.Empty(
            root.Attributes);
    }

    [Fact]
    public void FindAttribute_ShouldReturnNestedAttribute()
    {
        var root = new DesignCanvas();

        var node =
            new LogicNode();

        var attribute =
            new AttributeNode
            {
                Name = "Age"
            };

        node.Canvas.AddAttribute(
            attribute);

        root.AddNode(node);

        var result =
            root.FindAttribute(
                attribute.Id);

        Assert.Same(
            attribute,
            result);
    }

    [Fact]
    public void RemoveAttribute_ShouldRemoveNestedAttribute()
    {
        var root = new DesignCanvas();

        var node =
            new LogicNode();

        var attribute =
            new AttributeNode
            {
                Name = "Age"
            };

        node.Canvas.AddAttribute(
            attribute);

        root.AddNode(node);

        var removed =
            root.RemoveAttribute(
                attribute.Id);

        Assert.True(removed);

        Assert.Null(
            root.FindAttribute(
                attribute.Id));
    }

    [Fact]
    public void ExtractAttribute_ShouldReturnAttribute()
    {
        var canvas = new DesignCanvas();

        var attribute =
            new AttributeNode
            {
                Name = "Age"
            };

        canvas.AddAttribute(attribute);

        var extracted =
            canvas.ExtractAttribute(
                attribute.Id);

        Assert.Same(
            attribute,
            extracted);
    }

    [Fact]
    public void ExtractAttribute_ShouldRemoveAttribute()
    {
        var canvas = new DesignCanvas();

        var attribute =
            new AttributeNode
            {
                Name = "Age"
            };

        canvas.AddAttribute(attribute);

        canvas.ExtractAttribute(
            attribute.Id);

        Assert.Empty(
            canvas.Attributes);
    }

    [Fact]
    public void FindAttributeCanvas_ShouldReturnRootCanvas()
    {
        var root = new DesignCanvas();

        var attribute =
            new AttributeNode
            {
                Name = "Age"
            };

        root.AddAttribute(attribute);

        var canvas =
            root.FindAttributeCanvas(
                attribute.Id);

        Assert.Same(
            root,
            canvas);
    }

    [Fact]
    public void FindAttributeCanvas_ShouldReturnNestedCanvas()
    {
        var root = new DesignCanvas();

        var node =
            new LogicNode();

        var attribute =
            new AttributeNode
            {
                Name = "Age"
            };

        node.Canvas.AddAttribute(
            attribute);

        root.AddNode(node);

        var canvas =
            root.FindAttributeCanvas(
                attribute.Id);

        Assert.Same(
            node.Canvas,
            canvas);
    }

    [Fact]
    public void FindAttributeCanvas_ShouldReturnNull_WhenAttributeDoesNotExist()
    {
        var root = new DesignCanvas();

        var canvas =
            root.FindAttributeCanvas(
                Guid.NewGuid());

        Assert.Null(canvas);
    }
}