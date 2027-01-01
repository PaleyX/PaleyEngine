using PaleyEngine.Blazor.Models;

namespace PaleyEngine.Blazor.Services;

/// <summary>
/// Provides HTTP access to Library operations exposed by
/// the PaleyEngine API.
/// </summary>
public sealed class LibraryService(HttpClient httpClient)
{
    /// <summary>
    /// Saves a new Library containing reusable Designer logic.
    /// </summary>
    /// <param name="name">The unique Library name.</param>
    /// <param name="definition">The Library XML definition.</param>
    /// <param name="notes">Optional descriptive notes.</param>
    /// <returns>The unique identifier of the saved Library.</returns>
    public async Task<Guid> SaveLibraryAsync(
        string name,
        string definition,
        string? notes)
    {
        // Construct the request expected by POST /libraries.
        var request = new
        {
            Name = name,
            Definition = definition,
            Notes = notes
        };

        using var response =
            await httpClient.PostAsJsonAsync(
                "/libraries",
                request);

        // Throw if the API rejected the request.
        response.EnsureSuccessStatusCode();

        // Read the identifier returned by the API.
        var result =
            await response.Content.ReadFromJsonAsync<SaveLibraryResponse>();

        return result?.Id
               ?? throw new InvalidOperationException(
                   "No Library identifier returned.");
    }

    /// <summary>
    /// Retrieves the Libraries belonging to the current database.
    /// Libraries are returned alphabetically by name.
    /// </summary>
    public async Task<List<StoredItemSummary>> ListLibrariesAsync()
    {
        var libraries =
            await httpClient.GetFromJsonAsync<List<StoredItemSummary>>(
                "/libraries");

        return libraries
               ?? throw new InvalidOperationException(
                   "No Library list returned.");
    }

    /// <summary>
    /// Retrieves a saved Library's XML definition and metadata.
    /// </summary>
    /// <param name="id">The Library identifier.</param>
    /// <returns>
    /// The saved Library information, or null if not found.
    /// </returns>
    public async Task<StoredDefinition?> GetLibraryInfoAsync(Guid id)
    {
        using var response = await httpClient.GetAsync(
            $"/libraries/{id}");

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<StoredDefinition>();
    }

    /// <summary>
    /// Response returned when a Library is successfully saved.
    /// </summary>
    private sealed record SaveLibraryResponse(Guid Id);
}