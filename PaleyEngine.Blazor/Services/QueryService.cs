using System.Text;
using PaleyEngine.Blazor.Models;

namespace PaleyEngine.Blazor.Services;

public sealed class QueryService(HttpClient httpClient)
{
    public async Task<QueryResultDto> ExecuteAsync(
        string xml,
        Guid sessionId)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/query");

        request.Content =
            new StringContent(
                xml,
                Encoding.UTF8,
                "application/xml");

        request.Headers.Add(
            "X-Session-Id",
            sessionId.ToString());

        using var response = await httpClient.SendAsync(request);

        response.EnsureSuccessStatusCode();

        return (await response.Content
                   .ReadFromJsonAsync<QueryResultDto>())
               ?? throw new InvalidOperationException(
                   "No response returned.");
    }
}