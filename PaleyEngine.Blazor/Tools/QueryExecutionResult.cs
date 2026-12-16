namespace PaleyEngine.Blazor.Tools;

public sealed record QueryExecutionResult(
    long Universe,
    long Selection,
    TimeSpan Duration);