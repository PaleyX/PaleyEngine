namespace PaleyEngine.Blazor.Tools;

public sealed record QueryExecutionResult(
    Guid QueryId,
    string Signature,
    long Universe,
    long Selection,
    TimeSpan Duration);