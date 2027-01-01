using PaleyEngine.Blazor.Designer;
using PaleyEngine.Blazor.Models;
using PaleyEngine.Blazor.Tools;

namespace PaleyEngine.Blazor.Tests.Designer;

/// <summary>
/// Regression tests for Designer interactions.
///
/// These tests exercise the interaction controller rather than
/// manipulating canvas collections directly.
///
/// In particular, drag operations must preserve the identity
/// and properties of existing Designer nodes.
/// </summary>
public sealed class DesignerInteractionControllerTests
{
    [Fact]
    public void DragLibraryBetweenNestedCanvases_PreservesIdentityAndPosition()
    {
        // Arrange: two nested logic canvases.
        var root = new DesignCanvas();

        var source = new LogicNode
        {
            Type = "AND"
        };

        var destination = new LogicNode
        {
            Type = "OR"
        };

        root.AddNode(source);
        root.AddNode(destination);

        // The Library reference belongs initially to the
        // source canvas.
        var libraryId = Guid.NewGuid();

        var library = new LibraryNode
        {
            Name = "Test Library",
            LibraryId = libraryId,
            Left = 20,
            Top = 30
        };

        source.Canvas.AddLeaf(library);

        var originalId = library.Id;

        var state = new DesignerState();

        var controller = new DesignerInteractionController(
            root,
            state);

        // Register screen bounds for the root canvas and
        // both nested logic canvases.
        //
        // The destination is positioned at (400, 100).
        controller.UpdateCanvasBounds(new CanvasHitTestInfo
        {
            Id = Guid.Empty,
            Left = 0,
            Top = 0,
            Width = 1000,
            Height = 800
        });

        controller.UpdateCanvasBounds(new CanvasHitTestInfo
        {
            Id = source.Id,
            Left = 50,
            Top = 50,
            Width = 300,
            Height = 300
        });

        controller.UpdateCanvasBounds(new CanvasHitTestInfo
        {
            Id = destination.Id,
            Left = 400,
            Top = 100,
            Width = 300,
            Height = 300
        });

        // Begin dragging the existing Library.
        //
        // The pointer is offset by (10, 15) within the leaf.
        controller.BeginDrag(new MouseDragInfo
        {
            Id = library.Id,
            ClientX = 100,
            ClientY = 120,
            OffsetX = 10,
            OffsetY = 15
        });

        Assert.Equal(library.Id, state.DraggingId);
        Assert.NotNull(state.GhostLeaf);

        // Act: move the pointer into the destination canvas.
        //
        // Pointer position: (500, 200)
        // Destination origin: (400, 100)
        // Drag offset: (10, 15)
        //
        // Expected leaf position:
        // Left = 500 - 400 - 10 = 90
        // Top  = 200 - 100 - 15 = 85
        controller.UpdateDrag(new MouseDragInfo
        {
            Id = library.Id,
            ClientX = 500,
            ClientY = 200,
            OffsetX = 10,
            OffsetY = 15
        });

        Assert.Equal(destination.Id, state.DropTargetId);
        Assert.True(state.CanDrop);

        var changed = controller.EndDrag(library.Id);

        // Assert: the drag completed successfully.
        Assert.True(changed);

        // The Library no longer belongs to the source canvas.
        Assert.Empty(source.Canvas.Leaves);

        // The original object now belongs to the destination.
        var moved = Assert.Single(destination.Canvas.Leaves);

        Assert.Same(library, moved);

        // Both the Designer identity and saved Library
        // reference must remain unchanged.
        Assert.Equal(originalId, moved.Id);
        Assert.Equal(libraryId, library.LibraryId);

        // The position is relative to the destination canvas.
        Assert.Equal(90, moved.Left);
        Assert.Equal(85, moved.Top);

        // Recursive lookup must find the original object
        // at its new location.
        Assert.Same(
            destination.Canvas,
            root.FindCanvas<LibraryNode>(library.Id));

        // Completing the drag clears temporary interaction state.
        Assert.Null(state.DraggingId);
        Assert.Null(state.DropTargetId);
        Assert.Null(state.GhostLeaf);
        Assert.Null(state.CanDrop);

        // A successful move requests updated canvas bounds.
        Assert.Equal(1, state.BoundsVersion);
    }

    [Theory]
    [InlineData("AND")]
    [InlineData("OR")]
    [InlineData("NOT")]
    public void BeginDrag_LogicNode_CreatesGhostWithoutMovingOriginal(
    string type)
    {
        // Arrange
        var root = new DesignCanvas();

        var node = new LogicNode
        {
            Type = type,
            Left = 50,
            Top = 75,
            Width = 320,
            Height = 240
        };

        root.AddNode(node);

        var state = new DesignerState();

        var controller = new DesignerInteractionController(
            root,
            state);

        // Act
        controller.BeginDrag(new MouseDragInfo
        {
            Id = node.Id,
            ClientX = 200,
            ClientY = 150
        });

        // Assert
        Assert.Equal(node.Id, state.DraggingId);

        var ghost = Assert.IsType<LogicNode>(
            state.GhostLogicNode);

        Assert.NotSame(node, ghost);

        Assert.Equal(type, ghost.Type);
        Assert.Equal(320, ghost.Width);
        Assert.Equal(240, ghost.Height);

        Assert.Equal(200, ghost.Left);
        Assert.Equal(150, ghost.Top);

        Assert.Empty(ghost.Canvas.LogicNodes);
        Assert.Empty(ghost.Canvas.Leaves);

        // The original remains untouched.
        Assert.Equal(50, node.Left);
        Assert.Equal(75, node.Top);

        Assert.Same(node, root.FindNode(node.Id));
    }

    [Fact]
    public void UpdateDrag_LogicNode_MovesGhostNotOriginal()
    {
        // Arrange
        var root = new DesignCanvas();

        var node = new LogicNode
        {
            Type = "AND",
            Left = 50,
            Top = 75,
            Width = 300,
            Height = 200
        };

        root.AddNode(node);

        var state = new DesignerState();

        var controller = new DesignerInteractionController(
            root,
            state);

        controller.BeginDrag(new MouseDragInfo
        {
            Id = node.Id,
            ClientX = 100,
            ClientY = 120
        });

        var ghost = Assert.IsType<LogicNode>(
            state.GhostLogicNode);

        // Act
        controller.UpdateDrag(new MouseDragInfo
        {
            Id = node.Id,
            ClientX = 450,
            ClientY = 300
        });

        // Assert
        Assert.Same(ghost, state.GhostLogicNode);

        Assert.Equal(450, ghost.Left);
        Assert.Equal(300, ghost.Top);

        // The original has not moved.
        Assert.Equal(50, node.Left);
        Assert.Equal(75, node.Top);

        Assert.Same(node, root.FindNode(node.Id));
    }

    [Fact]
    public void EndDrag_InvalidDrop_ClearsLogicGhost()
    {
        // Arrange
        var root = new DesignCanvas();

        var node = new LogicNode
        {
            Type = "AND",
            Left = 50,
            Top = 75,
            Width = 300,
            Height = 200
        };

        root.AddNode(node);

        var state = new DesignerState();

        var controller = new DesignerInteractionController(
            root,
            state);

        controller.BeginDrag(new MouseDragInfo
        {
            Id = node.Id,
            ClientX = 100,
            ClientY = 120
        });

        Assert.NotNull(state.GhostLogicNode);

        // No canvas bounds have been registered,
        // so there is no valid drop target.
        controller.UpdateDrag(new MouseDragInfo
        {
            Id = node.Id,
            ClientX = 900,
            ClientY = 700
        });

        Assert.Null(state.DropTargetId);

        // Act
        var changed = controller.EndDrag(node.Id);

        // Assert
        Assert.False(changed);

        Assert.Null(state.GhostLogicNode);
        Assert.Null(state.DraggingId);
        Assert.Null(state.DropTargetId);
        Assert.Null(state.CanDrop);

        // The original remains unchanged.
        Assert.Same(node, root.FindNode(node.Id));
        Assert.Equal(50, node.Left);
        Assert.Equal(75, node.Top);
    }

    [Fact]
    public void ResetInteractions_ClearsTemporaryStateAndBounds()
    {
        // Arrange
        var root = new DesignCanvas();

        var node = new LogicNode
        {
            Type = "AND",
            Left = 50,
            Top = 75,
            Width = 300,
            Height = 200
        };

        root.AddNode(node);

        var state = new DesignerState();

        var controller = new DesignerInteractionController(
            root,
            state);

        controller.UpdateCanvasBounds(new CanvasHitTestInfo
        {
            Id = Guid.Empty,
            Left = 0,
            Top = 0,
            Width = 1000,
            Height = 800
        });

        controller.SelectNode(node.Id);

        controller.BeginDrag(new MouseDragInfo
        {
            Id = node.Id,
            ClientX = 100,
            ClientY = 120
        });

        Assert.NotNull(state.GhostLogicNode);
        Assert.NotEmpty(controller.CanvasBounds);

        var originalVersion = state.BoundsVersion;

        // Act
        controller.ResetInteractions();

        // Assert: selection and temporary interaction state.
        Assert.Null(state.SelectedId);
        Assert.Null(state.DraggingId);
        Assert.Null(state.DraggingTreeLeaf);
        Assert.Null(state.DropTargetId);
        Assert.Null(state.GhostLeaf);
        Assert.Null(state.GhostLogicNode);
        Assert.Null(state.CanDrop);

        // Cached geometry must be discarded.
        Assert.Empty(controller.CanvasBounds);

        // A fresh geometry update is requested.
        Assert.Equal(
            originalVersion + 1,
            state.BoundsVersion);

        // Resetting interactions must not modify Designer contents.
        Assert.Same(node, root.FindNode(node.Id));
    }
}