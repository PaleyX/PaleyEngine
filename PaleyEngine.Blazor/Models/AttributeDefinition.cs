namespace PaleyEngine.Blazor.Models;

public sealed record AttributeDefinition(
    int Id,
    string Name,
    string? Group,
    string Type);