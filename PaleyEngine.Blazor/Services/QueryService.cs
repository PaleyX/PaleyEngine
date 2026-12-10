using System.Net.Http.Json;
using System.Text;
using PaleyEngine.Blazor.Models;

namespace PaleyEngine.Blazor.Services;

public sealed class QueryService(
    HttpClient httpClient)
{
    public async Task<QueryResultDto> ExecuteAsync(
        string xml)
    {
        var content =
            new StringContent(
                xml,
                Encoding.UTF8,
                "application/xml");

        var response =
            await httpClient.PostAsync(
                "/query",
                content);

        response.EnsureSuccessStatusCode();

        return (await response.Content
                   .ReadFromJsonAsync<QueryResultDto>())
               ?? throw new InvalidOperationException(
                   "No response returned.");
    }
}