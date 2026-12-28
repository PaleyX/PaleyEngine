namespace PaleyEngine.Api.Endpoints;

/// <summary>
/// Defines the API endpoints for retrieving database metadata.
/// </summary>
public static class MetadataEndpoints
{
    /// <summary>
    /// Registers endpoints for attributes, values and filters.
    /// </summary>
    public static void MapMetadataEndpoints(this WebApplication app)
    {
        // Returns the non-system attributes in the database.
        app.MapGet(
            "/attributes",
            (PaleyEngine engine) =>
            {
                return engine.GetAttributes()
                    .Select(a => new
                    {
                        a.Id,
                        a.Name,
                        a.Group,
                        a.Type
                    });
            });

        // Returns the available values for an attribute.
        app.MapGet(
            "/attributes/{attributeDescription}/values",
            (string attributeDescription, PaleyEngine engine) =>
            {
                return engine.GetValues(attributeDescription)
                    .Select(v => new
                    {
                        v.Value,
                        v.Description,
                        v.Tally
                    });
            });

        // Returns the available database filters.
        app.MapGet(
            "/filters",
            (PaleyEngine engine) => engine.GetFilters());

        // Returns the description of the currently loaded database.
        app.MapGet(
            "/database",
            (PaleyEngine engine) =>
                Results.Json(engine.DatabaseDescription));
    }
}