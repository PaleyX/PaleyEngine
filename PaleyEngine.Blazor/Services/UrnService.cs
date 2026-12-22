namespace PaleyEngine.Blazor.Services;

/// <summary>
/// Retrieves permanent URNs from the PaleyEngine API.
///
/// The API generates URNs from a cached query result and streams
/// them over HTTP. This service deliberately does not buffer or
/// materialise the URNs, allowing very large selections to be
/// downloaded without loading them into Blazor server memory.
/// </summary>
public sealed class UrnService(HttpClient httpClient)
{
    /// <summary>
    /// Opens an HTTP response containing the permanent URNs
    /// selected by a previously executed query.
    ///
    /// The response body contains one URN per line.
    /// </summary>
    /// <remarks>
    /// ResponseHeadersRead causes SendAsync to return as soon as
    /// the HTTP response headers are available, rather than waiting
    /// for the entire response body to be downloaded.
    ///
    /// The returned HttpResponseMessage owns the response stream.
    /// The caller MUST dispose the response after consuming it.
    ///
    /// This method does not read, buffer or dispose the successful
    /// response because the caller needs access to its stream.
    /// </remarks>
    public async Task<HttpResponseMessage> GetUrnsAsync(
        Guid queryId,
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/query/{queryId}/urns");

        // The API uses the session identifier to locate the
        // cached query result belonging to this Blazor session.
        request.Headers.Add(
            "X-Session-Id",
            sessionId.ToString());

        // Only wait for the response headers.
        // The potentially large URN body remains unread.
        var response = await httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        try
        {
            // Reject unsuccessful API responses before returning
            // the response stream to the caller.
            response.EnsureSuccessStatusCode();

            // Ownership transfers to the caller.
            // The caller must dispose this response when finished.
            return response;
        }
        catch
        {
            // If validation fails, no caller owns the response,
            // so we must dispose it here.
            response.Dispose();
            throw;
        }
    }
}