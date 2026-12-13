namespace PaleyEngine.Blazor.Models;

public sealed class AttributeNode
{
    public Guid Id { get; } =
        Guid.NewGuid();

    public string Name { get; set; } = "";

    public int Left { get; set; }

    public int Top { get; set; }

    public int ZIndex { get; set; }
}