namespace PaleyEngine.Blazor.Models;

public sealed record ValueDefinition(
    string Value,
    string Description,
    long Tally);