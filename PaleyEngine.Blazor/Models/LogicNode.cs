namespace PaleyEngine.Blazor.Models;

public sealed class LogicNode
{
    public string Type { get; set; } = "AND";

    public int Left { get; set; }

    public int Top { get; set; }

    public int Width { get; set; }

    public int Height { get; set; }
}