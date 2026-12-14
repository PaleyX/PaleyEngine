namespace PaleyEngine.Blazor.Models;

public sealed class LogicNode : ILogicNode
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string Type { get; set; } = "AND";

    public int ZIndex { get; set; } = 0;

    public int Left { get; set; }

    public int Top { get; set; }

    public int Width { get; set; } = 300;

    public int Height { get; set; } = 200;

    public DesignCanvas Canvas { get; } = new();
}