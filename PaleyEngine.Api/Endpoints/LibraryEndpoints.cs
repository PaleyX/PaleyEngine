using PaleyEngine.Api.Libraries;
using PaleyEngine.StorageManager;

namespace PaleyEngine.Api.Endpoints;

/// <summary>
/// Defines the HTTP endpoints for managing saved Libraries.
/// </summary>
public static class LibraryEndpoints
{
    /// <summary>
    /// Registers the Library API endpoints.
    /// </summary>
    public static void MapLibraryEndpoints(this WebApplication app)
    {
        // Save a new Library.
        app.MapPost(
            "/libraries",
            (
                SaveLibraryRequest request,
                PaleyEngine engine,
                ILogger<Program> logger) =>
            {
                // Validate the required Library name.
                if (string.IsNullOrWhiteSpace(request.Name))
                {
                    return Results.BadRequest(new
                    {
                        Error = "Library name is required."
                    });
                }

                // Validate the required XML definition.
                if (string.IsNullOrWhiteSpace(request.Definition))
                {
                    return Results.BadRequest(new
                    {
                        Error = "Library definition is required."
                    });
                }

                // Use the API process account until authenticated
                // user identities are introduced.
                var userName = Environment.UserName;

                var user = new StorageUser(
                    userName,
                    userName);

                try
                {
                    var id = engine.SaveLibrary(
                        request.Name,
                        request.Definition,
                        request.Notes,
                        user);

                    logger.LogInformation(
                        "Library saved. Id={LibraryId} Name={LibraryName} User={User}",
                        id,
                        request.Name,
                        user.Id);

                    return Results.Created(
                        $"/libraries/{id}",
                        new
                        {
                            Id = id
                        });
                }
                catch (StorageManagerException ex)
                    when (ex.Message.Contains("already exists"))
                {
                    // Translate duplicate Library names into HTTP 409.
                    return Results.Conflict(new
                    {
                        Error = ex.Message
                    });
                }
                catch (Exception ex)
                {
                    logger.LogError(
                        ex,
                        "Failed to save Library '{LibraryName}'",
                        request.Name);

                    return Results.Problem(
                        "Unable to save the Library.");
                }
            });

        // List saved Libraries without transferring their XML.
        app.MapGet(
            "/libraries",
            (PaleyEngine engine) =>
            {
                return Results.Ok(
                    engine.ListLibraries()
                        .Select(library => new
                        {
                            library.Id,
                            library.Name,
                            library.ModifiedAt,
                            library.ModifiedBy
                        }));
            });

        // Retrieve a saved Library's definition and metadata.
        app.MapGet(
            "/libraries/{id:guid}",
            (Guid id, PaleyEngine engine) =>
            {
                var library = engine.GetLibrary(id);

                if (library is null)
                {
                    return Results.NotFound();
                }

                return Results.Ok(library);
            });
    }
}