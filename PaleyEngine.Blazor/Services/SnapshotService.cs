using System.Net.Http.Json;
using PaleyEngine.Blazor.Models;

namespace PaleyEngine.Blazor.Services;

/// <summary>
/// Provides HTTP access to Snapshot operations exposed by
/// the PaleyEngine API.
/// </summary>
public sealed class SnapshotService(HttpClient httpClient)
{
    /// <summary>
    /// Retrieves lightweight summaries of the Snapshots belonging
    /// to the current database, ordered alphabetically by name.
    ///
    /// Count XML and compressed bitmaps are not transferred.
    /// </summary>
    /// <returns>
    /// A list of saved Snapshot summaries.
    /// </returns>
    public async Task<List<StoredItemSummary>> ListSnapshotsAsync()
    {
        var snapshots =
            await httpClient.GetFromJsonAsync<List<StoredItemSummary>>(
                "/snapshots");

        return snapshots
               ?? throw new InvalidOperationException(
                   "No Snapshot list returned.");
    }

    /// <summary>
    /// Saves an executed query result as a Snapshot.
    /// The API handles permanent-URN translation and compression.
    /// </summary>
    /// <param name="name">The unique Snapshot name.</param>
    /// <param name="definition">The executed Count XML.</param>
    /// <param name="notes">Optional descriptive notes.</param>
    /// <param name="queryId">The retained query result identifier.</param>
    /// <param name="sessionId">The current Designer session.</param>
    /// <returns>The identifier of the saved Snapshot.</returns>
    public async Task<Guid> SaveSnapshotAsync(
        string name,
        string definition,
        string? notes,
        Guid queryId,
        Guid sessionId)
    {
        var request = new
        {
            Name = name,
            Definition = definition,
            Notes = notes,
            QueryId = queryId
        };

        using var message = new HttpRequestMessage(
            HttpMethod.Post,
            "/snapshots");

        message.Headers.Add(
            "X-Session-Id",
            sessionId.ToString());

        message.Content = JsonContent.Create(request);

        using var response =
            await httpClient.SendAsync(message);

        response.EnsureSuccessStatusCode();

        var result =
            await response.Content.ReadFromJsonAsync<SaveSnapshotResponse>();

        return result?.Id
               ?? throw new InvalidOperationException(
                   "No Snapshot identifier returned.");
    }

    /// <summary>
    /// Retrieves a saved Snapshot's Count XML, metadata and
    /// historical selection count, excluding its compressed bitmap.
    /// </summary>
    /// <param name="id">The Snapshot identifier.</param>
    /// <returns>
    /// The saved Snapshot information, or null if not found.
    /// </returns>
    public async Task<StoredSnapshotInfo?> GetSnapshotInfoAsync(Guid id)
    {
        using var response = await httpClient.GetAsync(
            $"/snapshots/{id}");

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<StoredSnapshotInfo>();
    }

    /// <summary>
    /// Response returned when a Snapshot is successfully saved.
    /// </summary>
    private sealed record SaveSnapshotResponse(Guid Id);
}