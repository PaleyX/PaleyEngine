using PaleyEngine.Blazor.Designer;
using PaleyEngine.Blazor.Models;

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
}