namespace PaleyEngine.Blazor.Models;

public sealed class LogicNode : ContainerNode
{
    public string Type { get; set; } = "AND";

    public int Width { get; set; } = 300;

    public int Height { get; set; } = 200;

    public DesignCanvas Canvas { get; } = new();
}