using PaleyEngine.Blazor.Models;

namespace PaleyEngine.Blazor.Services;

public sealed class ProfileService(HttpClient httpClient)
{
    public async Task<ProfileResultDto> GetProfileAsync(
        Guid queryId,
        string attributeName,
        Guid sessionId)
    {
        var attribute =
            Uri.EscapeDataString(attributeName);

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/query/{queryId}/profile/{attribute}");

        request.Headers.Add(
            "X-Session-Id",
            sessionId.ToString());

        using var response = await httpClient.SendAsync(request);

        response.EnsureSuccessStatusCode();

        return (await response.Content
                   .ReadFromJsonAsync<ProfileResultDto>())
               ?? throw new InvalidOperationException(
                   "No profile response returned.");
    }
}