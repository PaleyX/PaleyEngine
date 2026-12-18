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

}
