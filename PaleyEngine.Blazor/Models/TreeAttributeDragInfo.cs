namespace PaleyEngine.Blazor.Models;

public sealed class TreeAttributeDragInfo
{
    public AttributeDefinition Attribute { get; init; } = null!;

    public double ClientX { get; init; }

    public double ClientY { get; init; }

    public double OffsetX
    {
        get;
        init;
    }

    public double OffsetY
    {
        get;
        init;
    }
}