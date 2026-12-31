using PaleyEngine.Blazor.Models;

namespace PaleyEngine.Blazor.Designer;

public sealed class DesignerState
{
    public Guid? SelectedId { get; set; }

    public Guid? DraggingId { get; set; }

    public Guid? DropTargetId { get; set; }

    public long BoundsVersion { get; set; }

    public LeafNode? GhostLeaf { get; set; }

    public LogicNode? GhostLogicNode { get; set; }

    public TreeLeafDragInfo? DraggingTreeLeaf { get; set; }

    /// <summary>
    /// Indicates whether the current pointer position is a valid
    /// drop target during a drag operation.
    ///
    /// Null means no drag is active.
    /// True means the item can be dropped here.
    /// False means dropping here is not permitted.
    /// </summary>
    public bool? CanDrop { get; set; }

    /// <summary>
    /// Clears all temporary drag state without affecting
    /// the current selection or canvas state.
    /// </summary>
    public void ClearDrag()
    {
        DraggingId = null;
        DraggingTreeLeaf = null;
        DropTargetId = null;
        GhostLeaf = null;
        GhostLogicNode = null;
        CanDrop = null;
    }
}