using PaleyEngine.Blazor.Models;

namespace PaleyEngine.Blazor.Services;

public sealed class MetadataService(
    HttpClient httpClient)
{
    public async Task<List<AttributeDefinition>>
        GetAttributesAsync()
    {
        var attributes =
            await httpClient.GetFromJsonAsync<
                List<AttributeDefinition>>(
                "/attributes");

        return attributes
               ?? throw new InvalidOperationException(
                   "No response returned.");
    }
}
