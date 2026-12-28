using PaleyEngine.Blazor.Models;

namespace PaleyEngine.Blazor.Services;

public sealed class MetadataService(HttpClient httpClient)
{
    public async Task<List<AttributeDefinition>> GetAttributesAsync()
    {
        var attributes =
            await httpClient.GetFromJsonAsync<
                List<AttributeDefinition>>(
                "/attributes");

        return attributes
               ?? throw new InvalidOperationException(
                   "No response returned.");
    }

    public async Task<List<ValueDefinition>> GetValuesAsync(string attributeName)
    {
        var values =
            await httpClient.GetFromJsonAsync<
                List<ValueDefinition>>(
                $"/attributes/{Uri.EscapeDataString(attributeName)}/values");

        return values
               ?? throw new InvalidOperationException(
                   "No response returned.");
    }

    public async Task<List<string>> GetFiltersAsync()
    {
        var filters =
            await httpClient.GetFromJsonAsync<List<string>>(
                "/filters");

        return filters
               ?? throw new InvalidOperationException(
                   "No response returned.");
    }

    /// <summary>
    /// Returns the description of the currently loaded database.
    /// The value originates from DatabaseDescription in info.lki.
    /// </summary>
    public async Task<string> GetDatabaseNameAsync()
    {
        return await httpClient.GetFromJsonAsync<string>(
            "/database")
            ?? throw new InvalidOperationException(
                "No database name returned.");
    }
}
