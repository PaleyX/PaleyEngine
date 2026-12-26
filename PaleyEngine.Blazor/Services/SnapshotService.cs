using System.Net.Http.Json;

namespace PaleyEngine.Blazor.Services;

/// <summary>
/// Provides HTTP access to Snapshot operations exposed by
/// the PaleyEngine API.
/// </summary>
public sealed class SnapshotService(HttpClient httpClient)
{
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
    /// Response returned when a Snapshot is successfully saved.
    /// </summary>
    private sealed record SaveSnapshotResponse(Guid Id);
}