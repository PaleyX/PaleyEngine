namespace PaleyEngine.Blazor.Designer;

public sealed class DesignerState
{
    public Guid? SelectedId { get; set; }

    public Guid? DraggingId { get; set; }

    public Guid? DropTargetId { get; set; }

    public long BoundsVersion { get; set; }
}