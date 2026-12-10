namespace PaleyEngine.Blazor.Models;

public sealed class MouseResizeInfo
{
    public Guid Id { get; init; }

    public double ClientX { get; init; }

    public double ClientY { get; init; }

    public ResizeDirection Direction { get; init; }
}