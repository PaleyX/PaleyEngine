namespace PaleyEngine.Blazor.Models;

public sealed record QueryResultDto(
    Guid QueryId,
    long UniverseCount,
    long SelectionCount);