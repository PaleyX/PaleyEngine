namespace PaleyEngine.Blazor.Models;

public sealed class MouseMoveInfo
{
    public Guid Id { get; init; }

    public double ClientX { get; init; }

    public double ClientY { get; init; }
}