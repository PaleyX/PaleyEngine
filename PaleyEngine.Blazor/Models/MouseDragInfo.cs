namespace PaleyEngine.Blazor.Models;

public sealed class MouseDragInfo
{
    public Guid Id { get; init; }

    public double ClientX { get; init; }

    public double ClientY { get; init; }

    public double OffsetX { get; init; }

    public double OffsetY { get; init; }
}