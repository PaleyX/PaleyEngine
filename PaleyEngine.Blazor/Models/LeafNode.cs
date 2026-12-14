namespace PaleyEngine.Blazor.Models;

public abstract class LeafNode : ILeafNode
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public abstract string Name
    {
        get;
        set;
    }

    public int Left { get; set; }

    public int Top { get; set; }

    public int ZIndex { get; set; }
}