namespace PaleyEngine.Blazor.Models;

public sealed class ProfileRow
{
    public string Value { get; init; } = "";

    public string Description { get; init; } = "";

    public long Universe { get; init; }

    public long Selection { get; init; }

    public double UniversePct { get; init; }

    public double SelectionPct { get; init; }

    public double Index { get; init; }

    public double ZScore { get; init; }

    public double IndexBarWidth { get; init; }

    public string IndexBarClass { get; init; } = "";

    public double NegativeBarWidth { get; init; }

    public double PositiveBarWidth { get; init; }
}