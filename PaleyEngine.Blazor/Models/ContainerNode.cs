namespace PaleyEngine.Blazor.Models;

public abstract class ContainerNode : IContainerNode
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public abstract DesignCanvas Canvas
    {
        get;
    }

    public int Left { get; set; }

    public int Top { get; set; }

    public int ZIndex { get; set; }
}