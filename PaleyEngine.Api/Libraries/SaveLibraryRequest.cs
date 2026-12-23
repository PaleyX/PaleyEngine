namespace PaleyEngine.Api.Libraries;

/// <summary>
/// Request to save a new Library containing reusable query logic.
/// </summary>
/// <param name="Name">Unique Library name.</param>
/// <param name="Definition">XML defining the Library logic.</param>
/// <param name="Notes">Optional descriptive notes.</param>
public sealed record SaveLibraryRequest(
    string Name,
    string Definition,
    string? Notes);