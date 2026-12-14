namespace PaleyEngine.Blazor.Models;

public abstract class ContainerNode : ILogicNode
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public int Left { get; set; }

    public int Top { get; set; }

    public int ZIndex { get; set; }
}