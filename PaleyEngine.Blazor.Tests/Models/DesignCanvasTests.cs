using PaleyEngine.Blazor.Models;
using PaleyEngine.Blazor.Models.Unions;
using PaleyEngine.Blazor.Tools;

namespace PaleyEngine.Blazor.Tests.Models;

public sealed class DesignCanvasTests
{
    [Fact]
    public void AddNode_ShouldIncreaseNodeCount()
    {
        var canvas = new DesignCanvas();

        canvas.AddNode(new LogicNode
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

        Assert.Same(node, canvas.FindNode(node.Id));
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

        Assert.Same(child, canvas.FindNode(child.Id));
    }

    [Fact]
    public void FindNode_ShouldReturnNull_WhenNodeDoesNotExist()
    {
        var canvas = new DesignCanvas();

        Assert.Null(canvas.FindNode(Guid.NewGuid()));
    }

    [Fact]
    public void RemoveNode_ShouldRemoveDirectChild()
    {
        var canvas = new DesignCanvas();
        var node = new LogicNode();

        canvas.AddNode(node);

        Assert.True(canvas.RemoveNode(node.Id));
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

        Assert.True(canvas.RemoveNode(child.Id));
        Assert.Null(canvas.FindNode(child.Id));
        Assert.NotNull(canvas.FindNode(parent.Id));
    }

    [Fact]
    public void RemoveNode_ShouldReturnFalse_WhenNodeDoesNotExist()
    {
        var canvas = new DesignCanvas();

        Assert.False(canvas.RemoveNode(Guid.NewGuid()));
    }

    [Fact]
    public void ExtractNode_ShouldReturnNode()
    {
        var canvas = new DesignCanvas();
        var node = new LogicNode();

        canvas.AddNode(node);

        Assert.Same(node, canvas.ExtractNode(node.Id));
    }

    [Fact]
    public void ExtractNode_ShouldRemoveNodeFromTree()
    {
        var canvas = new DesignCanvas();
        var node = new LogicNode();

        canvas.AddNode(node);
        canvas.ExtractNode(node.Id);

        Assert.Null(canvas.FindNode(node.Id));
    }

    [Fact]
    public void ExtractNode_ShouldReturnNull_WhenNodeDoesNotExist()
    {
        var canvas = new DesignCanvas();

        Assert.Null(canvas.ExtractNode(Guid.NewGuid()));
    }

    [Fact]
    public void IsDescendant_ShouldReturnTrue_ForDirectChild()
    {
        var parent = new LogicNode();
        var child = new LogicNode();

        parent.Canvas.AddNode(child);

        var root = new DesignCanvas();

        Assert.True(root.IsDescendant(parent, child.Id));
    }

    [Fact]
    public void IsDescendant_ShouldReturnTrue_ForNestedChild()
    {
        var parent = new LogicNode();
        var child = new LogicNode();
        var grandChild = new LogicNode();

        child.Canvas.AddNode(grandChild);
        parent.Canvas.AddNode(child);

        var root = new DesignCanvas();

        Assert.True(root.IsDescendant(parent, grandChild.Id));
    }

    [Fact]
    public void IsDescendant_ShouldReturnFalse_ForUnrelatedNode()
    {
        var parent = new LogicNode();
        var unrelated = new LogicNode();

        var root = new DesignCanvas();

        Assert.False(root.IsDescendant(parent, unrelated.Id));
    }

    [Fact]
    public void Descendants_ShouldReturnAllNodes()
    {
        var canvas = new DesignCanvas();

        var andNode = new LogicNode();
        var orNode = new LogicNode();
        var notNode = new LogicNode();

        andNode.Canvas.AddNode(orNode);

        canvas.AddNode(andNode);
        canvas.AddNode(notNode);

        var nodes = canvas.Descendants().ToList();

        Assert.Equal(3, nodes.Count);
        Assert.Contains(andNode, nodes);
        Assert.Contains(orNode, nodes);
        Assert.Contains(notNode, nodes);
    }

    [Fact]
    public void MaxZIndex_ShouldReturnHighestValueInTree()
    {
        var canvas = new DesignCanvas();

        var parent = new LogicNode
        {
            ZIndex = 10
        };

        var child = new LogicNode
        {
            ZIndex = 20
        };

        parent.Canvas.AddNode(child);
        canvas.AddNode(parent);

        Assert.Equal(20, canvas.MaxZIndex);
    }

    [Fact]
    public void GetDepth_ShouldReturnZero_ForRootNode()
    {
        var canvas = new DesignCanvas();
        var node = new LogicNode();

        canvas.AddNode(node);

        Assert.Equal(0, canvas.GetDepth(node.Id));
    }

    [Fact]
    public void GetDepth_ShouldReturnOne_ForChildNode()
    {
        var canvas = new DesignCanvas();

        var parent = new LogicNode();
        var child = new LogicNode();

        parent.Canvas.AddNode(child);
        canvas.AddNode(parent);

        Assert.Equal(1, canvas.GetDepth(child.Id));
    }

    [Fact]
    public void GetDepth_ShouldReturnTwo_ForGrandChildNode()
    {
        var canvas = new DesignCanvas();

        var parent = new LogicNode();
        var child = new LogicNode();
        var grandChild = new LogicNode();

        child.Canvas.AddNode(grandChild);
        parent.Canvas.AddNode(child);
        canvas.AddNode(parent);

        Assert.Equal(2, canvas.GetDepth(grandChild.Id));
    }

    [Fact]
    public void GetDepth_ShouldReturnMinusOne_WhenNodeDoesNotExist()
    {
        var canvas = new DesignCanvas();

        Assert.Equal(-1, canvas.GetDepth(Guid.NewGuid()));
    }

    [Fact]
    public void MaxZIndex_ShouldReturnHighestRootNodeZIndex()
    {
        var canvas = new DesignCanvas();

        canvas.AddNode(new LogicNode { ZIndex = 5 });
        canvas.AddNode(new LogicNode { ZIndex = 20 });
        canvas.AddNode(new LogicNode { ZIndex = 10 });

        Assert.Equal(20, canvas.MaxZIndex);
    }

    [Fact]
    public void MaxZIndex_ShouldReturnZero_WhenCanvasIsEmpty()
    {
        var canvas = new DesignCanvas();

        Assert.Equal(0, canvas.MaxZIndex);
    }

    [Fact]
    public void RemoveAttribute_ShouldRemoveAttribute()
    {
        var canvas = new DesignCanvas();

        var attribute = new AttributeNode
        {
            Name = "Age"
        };

        canvas.AddAttribute(attribute);

        Assert.True(canvas.RemoveAttribute(attribute.Id));
        Assert.Empty(canvas.Attributes);
    }

    [Fact]
    public void RemoveAttribute_ShouldReturnFalse_WhenAttributeDoesNotExist()
    {
        var canvas = new DesignCanvas();

        Assert.False(canvas.RemoveAttribute(Guid.NewGuid()));
    }

    [Fact]
    public void AddAttribute_ShouldAddAttributeToNestedCanvas()
    {
        var root = new DesignCanvas();

        var logicNode = new LogicNode
        {
            Type = "NOT"
        };

        root.AddNode(logicNode);

        logicNode.Canvas.AddAttribute(new AttributeNode
        {
            Name = "Age"
        });

        Assert.Single(logicNode.Canvas.Attributes);
        Assert.Empty(root.Attributes);
    }

    [Fact]
    public void FindAttribute_ShouldReturnNestedAttribute()
    {
        var root = new DesignCanvas();
        var node = new LogicNode();

        var attribute = new AttributeNode
        {
            Name = "Age"
        };

        node.Canvas.AddAttribute(attribute);
        root.AddNode(node);

        Assert.Same(attribute, root.FindAttribute(attribute.Id));
    }

    [Fact]
    public void RemoveAttribute_ShouldRemoveNestedAttribute()
    {
        var root = new DesignCanvas();
        var node = new LogicNode();

        var attribute = new AttributeNode
        {
            Name = "Age"
        };

        node.Canvas.AddAttribute(attribute);
        root.AddNode(node);

        Assert.True(root.RemoveAttribute(attribute.Id));
        Assert.Null(root.FindAttribute(attribute.Id));
    }

    [Fact]
    public void ExtractAttribute_ShouldReturnAttribute()
    {
        var canvas = new DesignCanvas();

        var attribute = new AttributeNode
        {
            Name = "Age"
        };

        canvas.AddAttribute(attribute);

        Assert.Same(attribute, canvas.ExtractAttribute(attribute.Id));
    }

    [Fact]
    public void ExtractAttribute_ShouldRemoveAttribute()
    {
        var canvas = new DesignCanvas();

        var attribute = new AttributeNode
        {
            Name = "Age"
        };

        canvas.AddAttribute(attribute);
        canvas.ExtractAttribute(attribute.Id);

        Assert.Empty(canvas.Attributes);
    }

    [Fact]
    public void FindAttributeCanvas_ShouldReturnRootCanvas()
    {
        var root = new DesignCanvas();

        var attribute = new AttributeNode
        {
            Name = "Age"
        };

        root.AddAttribute(attribute);

        Assert.Same(
            root,
            root.FindAttributeCanvas(attribute.Id));
    }

    [Fact]
    public void FindAttributeCanvas_ShouldReturnNestedCanvas()
    {
        var root = new DesignCanvas();
        var node = new LogicNode();

        var attribute = new AttributeNode
        {
            Name = "Age"
        };

        node.Canvas.AddAttribute(attribute);
        root.AddNode(node);

        Assert.Same(
            node.Canvas,
            root.FindAttributeCanvas(attribute.Id));
    }

    [Fact]
    public void FindAttributeCanvas_ShouldReturnNull_WhenAttributeDoesNotExist()
    {
        var root = new DesignCanvas();

        Assert.Null(
            root.FindAttributeCanvas(Guid.NewGuid()));
    }

    // ---------------------------------------------------------
    // Library node tests
    // ---------------------------------------------------------

    [Fact]
    public void LibraryNode_CanBeAddedAndFound()
    {
        var canvas = new DesignCanvas();

        var libraryId = Guid.NewGuid();

        var library = new LibraryNode
        {
            Name = "Test Library",
            LibraryId = libraryId
        };

        canvas.AddLeaf(library);

        // The Library is stored in the canvas leaf collection.
        Assert.Single(canvas.Leaves);
        Assert.Contains(library, canvas.Leaves);

        // The canvas node can be found by its own identifier.
        Assert.Same(
            library,
            canvas.Find<LibraryNode>(library.Id));

        // The reference to the saved Library is preserved.
        Assert.Equal(libraryId, library.LibraryId);
    }

    [Fact]
    public void LibraryNode_CanMoveBetweenNestedCanvases()
    {
        var root = new DesignCanvas();

        var source = new LogicNode
        {
            Type = "AND"
        };

        var destination = new LogicNode
        {
            Type = "OR"
        };

        var library = new LibraryNode
        {
            Name = "Test Library",
            LibraryId = Guid.NewGuid()
        };

        source.Canvas.AddLeaf(library);

        root.AddNode(source);
        root.AddNode(destination);

        // Verify the original containing canvas.
        Assert.Same(
            source.Canvas,
            root.FindCanvas<LibraryNode>(library.Id));

        // Extract the Library reference.
        var extracted = root.Extract<LibraryNode>(library.Id);

        Assert.Same(library, extracted);
        Assert.Empty(source.Canvas.Leaves);

        // Move it into the destination canvas.
        destination.Canvas.AddLeaf(extracted!);

        Assert.Same(
            destination.Canvas,
            root.FindCanvas<LibraryNode>(library.Id));

        // Moving the node must not change its Library reference.
        Assert.Equal(
            library.LibraryId,
            extracted!.LibraryId);
    }

    [Fact]
    public void LibraryNodes_CanReferenceSameLibrary()
    {
        var canvas = new DesignCanvas();

        var libraryId = Guid.NewGuid();

        var first = new LibraryNode
        {
            Name = "Shared Library",
            LibraryId = libraryId
        };

        var second = new LibraryNode
        {
            Name = "Shared Library",
            LibraryId = libraryId
        };

        canvas.AddLeaf(first);
        canvas.AddLeaf(second);

        // Each Designer node has an independent identity.
        Assert.NotEqual(first.Id, second.Id);

        // Both reference the same saved Library.
        Assert.Equal(libraryId, first.LibraryId);
        Assert.Equal(libraryId, second.LibraryId);

        Assert.Equal(2, canvas.Leaves.Count);
    }

    [Fact]
    public void DesignerNode_ShouldAcceptFlatLeafTypes()
    {
        var attribute = new AttributeNode
        {
            Name = "Age"
        };

        DesignerNode node = attribute;

        var name = node switch
        {
            LogicNode logic => logic.Type,
            AttributeNode attr => attr.Name,
            LibraryNode library => library.Name,
            SnapshotNode snapshot => snapshot.Name
        };

        Assert.Equal("Age", name);
    }

    [Fact]
    public void AddContents_TransfersNodesAndEmptiesSource()
    {
        var source = new DesignCanvas();
        var destination = new DesignCanvas();

        var logic = new LogicNode
        {
            Type = "AND",
            Left = 50,
            Top = 75
        };

        var attribute = new AttributeNode
        {
            Name = "Director",
            Left = 20,
            Top = 30
        };

        source.AddNode(logic);
        source.AddAttribute(attribute);

        destination.AddContents(source);

        Assert.Same(
            logic,
            Assert.Single(destination.LogicNodes));

        Assert.Same(
            attribute,
            Assert.Single(destination.Attributes));

        Assert.Empty(source.LogicNodes);
        Assert.Empty(source.Leaves);
    }

    [Fact]
    public void AddContents_PreservesExistingNodes()
    {
        var source = new DesignCanvas();
        var destination = new DesignCanvas();

        var existing = new AttributeNode
        {
            Name = "Existing"
        };

        var incoming = new AttributeNode
        {
            Name = "Incoming"
        };

        destination.AddAttribute(existing);
        source.AddAttribute(incoming);

        destination.AddContents(source);

        Assert.Equal(2, destination.Attributes.Count());

        Assert.Contains(
            existing,
            destination.Attributes);

        Assert.Contains(
            incoming,
            destination.Attributes);
    }

    [Fact]
    public void AddContents_PreservesNestedLogic()
    {
        var source = new DesignCanvas();
        var destination = new DesignCanvas();

        var outer = new LogicNode
        {
            Type = "OR"
        };

        var inner = new LogicNode
        {
            Type = "AND"
        };

        var attribute = new AttributeNode
        {
            Name = "Director"
        };

        inner.Canvas.AddAttribute(attribute);
        outer.Canvas.AddNode(inner);
        source.AddNode(outer);

        destination.AddContents(source);

        var restoredOuter =
            Assert.Single(destination.LogicNodes);

        var restoredInner =
            Assert.Single(restoredOuter.Canvas.LogicNodes);

        var restoredAttribute =
            Assert.Single(restoredInner.Canvas.Attributes);

        Assert.Same(outer, restoredOuter);
        Assert.Same(inner, restoredInner);
        Assert.Same(attribute, restoredAttribute);

        Assert.Empty(source.LogicNodes);
    }

    [Fact]
    public void AddContents_RejectsSelfTransfer()
    {
        var canvas = new DesignCanvas();

        canvas.AddNode(new LogicNode());

        Assert.Throws<ArgumentException>(
            () => canvas.AddContents(canvas));

        Assert.Single(canvas.LogicNodes);
    }

    [Fact]
    public void AddContents_RejectsNull()
    {
        var canvas = new DesignCanvas();

        Assert.Throws<ArgumentNullException>(
            () => canvas.AddContents(null!));
    }

    [Fact]
    public void ReplaceContents_ReplacesExistingNodes()
    {
        var destination = new DesignCanvas();
        var source = new DesignCanvas();

        var existing = new AttributeNode
        {
            Name = "Existing"
        };

        var incoming = new AttributeNode
        {
            Name = "Incoming"
        };

        destination.AddAttribute(existing);
        source.AddAttribute(incoming);

        destination.ReplaceContents(source);

        Assert.Same(
            incoming,
            Assert.Single(destination.Attributes));

        Assert.DoesNotContain(
            existing,
            destination.Attributes);

        Assert.Empty(source.Leaves);
    }

    [Fact]
    public void ReplaceContents_PreservesDestinationCanvas()
    {
        var destination = new DesignCanvas();
        var reference = destination;

        var source = new DesignCanvas();

        source.AddNode(new LogicNode
        {
            Type = "OR"
        });

        destination.ReplaceContents(source);

        Assert.Same(reference, destination);
        Assert.Single(reference.LogicNodes);
    }

    [Fact]
    public void ReplaceContents_PreservesNestedLogic()
    {
        var destination = new DesignCanvas();
        var source = new DesignCanvas();

        destination.AddNode(new LogicNode
        {
            Type = "NOT"
        });

        var outer = new LogicNode
        {
            Type = "AND"
        };

        var inner = new LogicNode
        {
            Type = "OR"
        };

        outer.Canvas.AddNode(inner);
        source.AddNode(outer);

        destination.ReplaceContents(source);

        var restoredOuter =
            Assert.Single(destination.LogicNodes);

        var restoredInner =
            Assert.Single(restoredOuter.Canvas.LogicNodes);

        Assert.Same(outer, restoredOuter);
        Assert.Same(inner, restoredInner);

        Assert.Empty(source.LogicNodes);
    }

    [Fact]
    public void ReplaceContents_RejectsSelfReplacement()
    {
        var canvas = new DesignCanvas();

        canvas.AddNode(new LogicNode());

        Assert.Throws<ArgumentException>(
            () => canvas.ReplaceContents(canvas));

        Assert.Single(canvas.LogicNodes);
    }
}