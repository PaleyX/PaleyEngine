using PaleyEngine.Blazor.Models;
using PaleyEngine.Blazor.Tools;

namespace PaleyEngine.Blazor.Designer;

/// <summary>
/// Coordinates interactions with the Designer canvas.
///
/// Operates on the existing canvas and interaction state,
/// without owning their lifetimes.
/// </summary>
public sealed class DesignerInteractionController(DesignCanvas rootCanvas, DesignerState state)
{
    private readonly Dictionary<Guid, CanvasHitTestInfo> _canvasBounds = [];

    public IReadOnlyDictionary<Guid, CanvasHitTestInfo> CanvasBounds =>
        _canvasBounds;

    private Guid? _lastDropTargetId;

    private Guid? _movingId;

    private double _moveStartX;
    private double _moveStartY;

    private int _moveStartLeft;
    private int _moveStartTop;

    private Guid? _resizingId;

    private double _resizeStartX;
    private double _resizeStartY;

    private int _resizeStartWidth;
    private int _resizeStartHeight;

    private int _resizeStartLeft;
    private int _resizeStartTop;

    private double _lastDragX;
    private double _lastDragY;

    private double _attributeOffsetX;
    private double _attributeOffsetY;

    /// <summary>
    /// Selects a logic node or attribute and brings logic
    /// nodes to the front of their canvas.
    /// </summary>
    public void SelectNode(Guid id)
    {
        state.SelectedId = id;

        var node = rootCanvas.FindNode(id);

        node?.ZIndex = rootCanvas.MaxZIndex + 1;
    }

    /// <summary>
    /// Removes a logic node and clears its selection
    /// if it was selected.
    /// </summary>
    public LogicNode? DeleteNode(Guid id)
    {
        var node = rootCanvas.FindNode(id);

        if (node is null)
        {
            return null;
        }

        rootCanvas.RemoveNode(id);

        if (state.SelectedId == id)
        {
            state.SelectedId = null;
        }

        return node;
    }

    /// <summary>
    /// Begins moving a logic node and records its initial position.
    /// </summary>
    public void BeginMove(MouseMoveInfo info)
    {
        SelectNode(info.Id);

        _movingId = info.Id;

        _moveStartX = info.ClientX;
        _moveStartY = info.ClientY;

        var node = rootCanvas.FindNode(info.Id);

        if (node is null)
        {
            return;
        }

        _moveStartLeft = node.Left;
        _moveStartTop = node.Top;
    }

    /// <summary>
    /// Updates the position of the node currently being moved.
    /// Returns true when the node's position was updated.
    /// </summary>
    public bool UpdateMove(MouseMoveInfo info)
    {
        if (_movingId != info.Id)
        {
            return false;
        }

        var node = rootCanvas.FindNode(info.Id);

        if (node is null)
        {
            return false;
        }

        var deltaX = info.ClientX - _moveStartX;
        var deltaY = info.ClientY - _moveStartY;

        node.Left = Math.Max(
            0,
            _moveStartLeft + (int)deltaX);

        node.Top = Math.Max(
            0,
            _moveStartTop + (int)deltaY);

        return true;
    }

    /// <summary>
    /// Ends the current node movement.
    /// </summary>
    public void EndMove(MouseMoveInfo info)
    {
        _movingId = null;
    }

    /// <summary>
    /// Begins resizing a logic node and records its original bounds.
    /// </summary>
    public void BeginResize(MouseResizeInfo info)
    {
        SelectNode(info.Id);

        _resizingId = info.Id;

        _resizeStartX = info.ClientX;
        _resizeStartY = info.ClientY;

        var node = rootCanvas.FindNode(info.Id);

        if (node is null)
        {
            return;
        }

        _resizeStartLeft = node.Left;
        _resizeStartTop = node.Top;

        _resizeStartWidth = node.Width;
        _resizeStartHeight = node.Height;
    }

    /// <summary>
    /// Updates the dimensions and position of the node being resized.
    /// Returns true when the node was found and processed.
    /// </summary>
    public bool UpdateResize(MouseResizeInfo info)
    {
        if (_resizingId != info.Id)
        {
            return false;
        }

        var node = rootCanvas.FindNode(info.Id);

        if (node is null)
        {
            return false;
        }

        var deltaX = info.ClientX - _resizeStartX;
        var deltaY = info.ClientY - _resizeStartY;

        switch (info.Direction)
        {
            case ResizeDirection.BottomRight:

                node.Width = Math.Max(
                    100,
                    _resizeStartWidth + (int)deltaX);

                node.Height = Math.Max(
                    80,
                    _resizeStartHeight + (int)deltaY);

                break;

            case ResizeDirection.BottomLeft:

                var newWidth =
                    _resizeStartWidth - (int)deltaX;

                var newLeft =
                    _resizeStartLeft + (int)deltaX;

                if (newWidth >= 100 && newLeft >= 0)
                {
                    node.Left = newLeft;
                    node.Width = newWidth;
                }

                node.Height = Math.Max(
                    80,
                    _resizeStartHeight + (int)deltaY);

                break;

            case ResizeDirection.TopRight:

                node.Width = Math.Max(
                    100,
                    _resizeStartWidth + (int)deltaX);

                var topRightHeight =
                    _resizeStartHeight - (int)deltaY;

                var topRightTop =
                    _resizeStartTop + (int)deltaY;

                if (topRightHeight >= 80 &&
                    topRightTop >= 0)
                {
                    node.Top = topRightTop;
                    node.Height = topRightHeight;
                }

                break;

            case ResizeDirection.TopLeft:

                var topLeftWidth =
                    _resizeStartWidth - (int)deltaX;

                var topLeftLeft =
                    _resizeStartLeft + (int)deltaX;

                if (topLeftWidth >= 100 &&
                    topLeftLeft >= 0)
                {
                    node.Left = topLeftLeft;
                    node.Width = topLeftWidth;
                }

                var topLeftHeight =
                    _resizeStartHeight - (int)deltaY;

                var topLeftTop =
                    _resizeStartTop + (int)deltaY;

                if (topLeftHeight >= 80 &&
                    topLeftTop >= 0)
                {
                    node.Top = topLeftTop;
                    node.Height = topLeftHeight;
                }

                break;
        }

        return true;
    }

    /// <summary>
    /// Ends the current resize operation.
    /// </summary>
    public void EndResize(MouseResizeInfo info)
    {
        _resizingId = null;
    }

    /// <summary>
    /// Updates the screen bounds of a Designer canvas.
    /// </summary>
    public void UpdateCanvasBounds(CanvasHitTestInfo info)
    {
        _canvasBounds[info.Id] = info;
    }

    /// <summary>
    /// Removes the bounds of a logic node and all nested canvases.
    /// </summary>
    public void RemoveCanvasBounds(LogicNode node)
    {
        _canvasBounds.Remove(node.Id);

        foreach (var child in node.Canvas.LogicNodes)
        {
            RemoveCanvasBounds(child);
        }
    }

    /// <summary>
    /// Signals that canvas bounds need to be refreshed.
    /// </summary>
    public void RefreshBounds()
    {
        state.BoundsVersion++;
    }

    /// <summary>
    /// Finds the deepest eligible canvas beneath the pointer.
    /// </summary>
    public void UpdateDropTarget(double clientX, double clientY)
    {
        state.DropTargetId = null;

        var bestDepth = -1;
        var bestZIndex = -1;

        var draggedNode =
            state.DraggingId is null
                ? null
                : rootCanvas.FindNode(
                    state.DraggingId.Value);

        foreach (var canvas in _canvasBounds.Values)
        {
            var withinX =
                clientX >= canvas.Left &&
                clientX <= canvas.Left + canvas.Width;

            var withinY =
                clientY >= canvas.Top &&
                clientY <= canvas.Top + canvas.Height;

            if (!withinX || !withinY)
            {
                continue;
            }

            var targetNode =
                canvas.Id == Guid.Empty
                    ? null
                    : rootCanvas.FindNode(canvas.Id);

            if (draggedNode is not null &&
                !DesignCanvasDragRules.CanDropNode(
                    rootCanvas,
                    draggedNode,
                    targetNode))
            {
                continue;
            }

            var depth =
                canvas.Id == Guid.Empty
                    ? -1
                    : rootCanvas.GetDepth(canvas.Id);

            var zIndex =
                canvas.Id == Guid.Empty
                    ? 0
                    : targetNode?.ZIndex ?? 0;

            if (depth > bestDepth ||
                (depth == bestDepth && zIndex > bestZIndex))
            {
                bestDepth = depth;
                bestZIndex = zIndex;

                state.DropTargetId = canvas.Id;
            }
        }

        // A drop is valid only when an eligible canvas was found.
        state.CanDrop = state.DropTargetId is not null;
    }

    /// <summary>
    /// Begins dragging an existing Designer leaf node.
    /// Creates a ghost for either an Attribute or Library.
    /// </summary>
    public void BeginDrag(MouseDragInfo info)
    {
        state.DraggingId = info.Id;

        _attributeOffsetX = info.OffsetX;
        _attributeOffsetY = info.OffsetY;

        // Find any leaf type, not just Attributes.
        var leaf = rootCanvas.Find<LeafNode>(info.Id);

        if (leaf is not null)
        {
            // Create a visual ghost without changing the
            // original node's identity or position.
            state.GhostLeaf = leaf switch
            {
                AttributeNode attribute => new AttributeNode
                {
                    Name = attribute.Name,
                    Left = (int)(info.ClientX - _attributeOffsetX),
                    Top = (int)(info.ClientY - _attributeOffsetY),
                    ZIndex = 100000
                },

                LibraryNode library => new LibraryNode
                {
                    Name = library.Name,
                    LibraryId = library.LibraryId,
                    Left = (int)(info.ClientX - _attributeOffsetX),
                    Top = (int)(info.ClientY - _attributeOffsetY),
                    ZIndex = 100000
                },

                SnapshotNode snapshot => new SnapshotNode
                {
                    Name = snapshot.Name,
                    SnapshotId = snapshot.SnapshotId,
                    Left = (int)(info.ClientX - _attributeOffsetX),
                    Top = (int)(info.ClientY - _attributeOffsetY),
                    ZIndex = 100000
                },

                _ => throw new NotSupportedException(
                    leaf.GetType().Name)
            };
        }
    }

    /// <summary>
    /// Updates the pointer position, ghost attribute and
    /// current eligible drop target.
    /// </summary>
    public void UpdateDrag(MouseDragInfo info)
    {
        if (state.DraggingId != info.Id)
        {
            return;
        }

        _lastDragX = info.ClientX;
        _lastDragY = info.ClientY;

        if (state.GhostLeaf is not null)
        {
            state.GhostLeaf.Left =
                (int)(
                    _lastDragX -
                    _attributeOffsetX);

            state.GhostLeaf.Top =
                (int)(
                    _lastDragY -
                    _attributeOffsetY);
        }

        UpdateDropTarget(
            info.ClientX,
            info.ClientY);
    }

    /// <summary>
    /// Completes an existing Designer drag operation.
    /// Determines whether the dragged item is a logic node
    /// or an attribute, then delegates to the appropriate handler.
    /// </summary>
    /// <returns>
    /// True when the Designer canvas needs refreshing.
    /// </returns>
    public bool EndDrag(Guid id)
    {
        _lastDropTargetId = state.DropTargetId;

        state.ClearDrag();

        // A drag released outside an eligible canvas is cancelled.
        if (_lastDropTargetId is null)
        {
            return false;
        }

        var draggedNode = rootCanvas.FindNode(id);

        if (draggedNode is not null)
        {
            EndNodeDrag(draggedNode);
            return true;
        }

        var draggedLeaf = rootCanvas.Find<ILeafNode>(id);

        if (draggedLeaf is not null)
        {
            EndLeafDrag(draggedLeaf);
            return true;
        }

        throw new UiException("Unknown drag item");
    }

    /// <summary>
    /// Moves a logic node to the selected target canvas.
    /// Preserves nested logic and prevents invalid drops.
    /// </summary>
    private void EndNodeDrag(LogicNode draggedNode)
    {
        var extractedNode =
            rootCanvas.ExtractNode(draggedNode.Id);

        if (extractedNode is null)
        {
            return;
        }

        LogicNode? targetNode = null;

        if (_lastDropTargetId != Guid.Empty)
        {
            targetNode = rootCanvas.FindNode(
                _lastDropTargetId!.Value);

            if (targetNode is null)
            {
                return;
            }

            if (!DesignCanvasDragRules.CanDropNode(
                    rootCanvas,
                    extractedNode,
                    targetNode))
            {
                rootCanvas.AddNode(extractedNode);
                RefreshBounds();
                return;
            }
        }

        CanvasHitTestInfo targetCanvas;

        if (targetNode is null)
        {
            targetCanvas = _canvasBounds[Guid.Empty];
        }
        else
        {
            targetCanvas = _canvasBounds[targetNode.Id];
        }

        var relativeX =
            (int)(_lastDragX - targetCanvas.Left);

        var relativeY =
            (int)(_lastDragY - targetCanvas.Top);

        extractedNode.Left = Math.Max(0, relativeX);
        extractedNode.Top = Math.Max(0, relativeY);

        if (targetNode is null)
        {
            rootCanvas.AddNode(extractedNode);
        }
        else
        {
            targetNode.Canvas.AddNode(extractedNode);
        }

        RefreshBounds();
    }

    /// <summary>
    /// Moves an existing Attribute or Library reference between
    /// Designer canvases, preserving its identity and properties.
    /// </summary>
    private void EndLeafDrag(ILeafNode leaf)
    {
        // Extract the original union from its containing canvas.
        var extracted = rootCanvas.ExtractLeaf(leaf.Id);

        if (extracted is null)
        {
            return;
        }

        var targetCanvas = GetDropCanvas();

        var canvasBounds =
            _canvasBounds[_lastDropTargetId!.Value];

        // The union contains either an AttributeNode, LibraryNode
        // or SnapshotNode
        // All inherit the positioning properties from LeafNode.
        var node = extracted.Value switch
        {
            AttributeNode attribute => (LeafNode)attribute,
            LibraryNode library => library,
            SnapshotNode snapshot => snapshot
        };

        node.Left = Math.Max(
            0,
            (int)(
                _lastDragX -
                canvasBounds.Left -
                _attributeOffsetX));

        node.Top = Math.Max(
            0,
            (int)(
                _lastDragY -
                canvasBounds.Top -
                _attributeOffsetY));

        // Reinsert the original union, not a converted LeafNode.
        targetCanvas.AddLeaf(extracted.Value);

        RefreshBounds();
    }


    /// <summary>
    /// Returns the canvas selected as the final drop target.
    /// </summary>
    private DesignCanvas GetDropCanvas()
    {
        if (_lastDropTargetId == Guid.Empty)
        {
            return rootCanvas;
        }

        var targetNode = rootCanvas.FindNode(
            _lastDropTargetId!.Value);

        return targetNode?.Canvas ?? rootCanvas;
    }

    /// <summary>
    /// Begins dragging an item from the Explorer.
    /// Creates a ghost leaf that follows the pointer.
    /// </summary>
    public void BeginTreeLeafDrag(TreeLeafDragInfo info)
    {
        state.DraggingTreeLeaf = info;

        var leaf = CreateLeaf(info);

        var node = leaf switch
        {
            AttributeNode attribute => (LeafNode)attribute,
            LibraryNode library => library,
            SnapshotNode snapshot => snapshot,
            null => throw new InvalidOperationException(
                "DesignerLeaf contains no node.")
        };

        node.Left = (int)(info.ClientX - info.OffsetX);
        node.Top = (int)(info.ClientY - info.OffsetY);
        node.ZIndex = 100000;

        state.GhostLeaf = node;
    }

    /// <summary>
    /// Updates the Explorer drag ghost and drop target.
    /// </summary>
    public void UpdateTreeLeafDrag(TreeLeafDragInfo info)
    {
        state.DraggingTreeLeaf = info;

        if (state.GhostLeaf is null)
        {
            return;
        }

        state.GhostLeaf.Left =
            (int)(info.ClientX - info.OffsetX);

        state.GhostLeaf.Top =
            (int)(info.ClientY - info.OffsetY);

        UpdateDropTarget(info.ClientX, info.ClientY);
    }

    /// <summary>
    /// Clears the temporary state associated with dragging
    /// an item from the Explorer.
    /// </summary>
    public void CancelTreeLeafDrag()
    {
        state.ClearDrag();
    }

    /// <summary>
    /// Adds an Explorer item to the selected Designer canvas.
    /// Supports Attributes and Library references.
    /// Returns the newly created leaf, or null if the drop
    /// cannot be completed.
    /// </summary>
    public LeafNode? DropTreeLeafOnDesigner(TreeLeafDragInfo info)
    {
        if (state.DropTargetId is null)
        {
            CancelTreeLeafDrag();
            return null;
        }

        DesignCanvas targetCanvas;
        CanvasHitTestInfo canvasBounds;

        if (state.DropTargetId == Guid.Empty)
        {
            targetCanvas = rootCanvas;
            canvasBounds = _canvasBounds[Guid.Empty];
        }
        else
        {
            var targetNode =
                rootCanvas.FindNode(state.DropTargetId.Value);

            if (targetNode is null)
            {
                CancelTreeLeafDrag();
                return null;
            }

            targetCanvas = targetNode.Canvas;
            canvasBounds = _canvasBounds[state.DropTargetId.Value];
        }

        var dragInfo = state.DraggingTreeLeaf;

        if (dragInfo is null)
        {
            CancelTreeLeafDrag();
            return null;
        }

        // Create the appropriate leaf using our C# 15 union.
        var leaf = CreateLeaf(info);

        var node = leaf switch
        {
            AttributeNode attribute => (LeafNode)attribute,
            LibraryNode library => library,
            SnapshotNode snapshot => snapshot,
            null => throw new InvalidOperationException(
                "DesignerLeaf contains no node.")
        };
        
        node.Left = Math.Max(
            0,
            (int)(
                dragInfo.ClientX -
                canvasBounds.Left -
                dragInfo.OffsetX));

        node.Top = Math.Max(
            0,
            (int)(
                dragInfo.ClientY -
                canvasBounds.Top -
                dragInfo.OffsetY));

        node.ZIndex = targetCanvas.MaxZIndex + 1;

        targetCanvas.AddLeaf(leaf);

        CancelTreeLeafDrag();
        RefreshBounds();

        return node;
    }

    /// <summary>
    /// Creates a supported Designer leaf from an Explorer item.
    /// The return type restricts the result to the leaf types
    /// declared in the DesignerLeaf union.
    /// </summary>
    /// <summary>
    /// Creates a supported Designer leaf from an Explorer item.
    /// The return type restricts the result to the leaf types
    /// declared in the DesignerLeaf union.
    /// </summary>
    private static DesignerLeaf CreateLeaf(TreeLeafDragInfo info)
    {
        return info.Item switch
        {
            ExplorerAttribute attribute => new AttributeNode
            {
                Name = attribute.Definition.Name
            },

            ExplorerLibrary library => new LibraryNode
            {
                Name = library.Definition.Name,
                LibraryId = library.Definition.Id
            },

            ExplorerSnapshot snapshot => new SnapshotNode
            {
                Name = snapshot.Definition.Name,
                SnapshotId = snapshot.Definition.Id
            }
        };
    }
}