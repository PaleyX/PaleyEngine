using PaleyEngine.Api.Query;
using PaleyEngine.Api.Snapshots;
using PaleyEngine.StorageManager;

namespace PaleyEngine.Api.Endpoints;

/// <summary>
/// Defines the HTTP endpoints for managing saved Snapshots.
/// </summary>
public static class SnapshotEndpoints
{
    /// <summary>
    /// Registers the Snapshot API endpoints.
    /// </summary>
    public static void MapSnapshotEndpoints(this WebApplication app)
    {
        app.MapPost(
            "/snapshots",
            (
                SaveSnapshotRequest request,
                HttpRequest httpRequest,
                QueryResultStore resultStore,
                PaleyEngine engine,
                ILogger<Program> logger) =>
            {
                // Validate the Snapshot name.
                if (string.IsNullOrWhiteSpace(request.Name))
                {
                    return Results.BadRequest(new
                    {
                        Error = "Snapshot name is required."
                    });
                }

                // Validate the Count XML is present.
                if (string.IsNullOrWhiteSpace(request.Definition))
                {
                    return Results.BadRequest(new
                    {
                        Error = "Snapshot definition is required."
                    });
                }

                // Validate the session identifier.
                if (!Guid.TryParse(
                        httpRequest.Headers["X-Session-Id"].ToString(),
                        out var sessionId) ||
                    sessionId == Guid.Empty)
                {
                    return Results.BadRequest(new
                    {
                        Error = "Invalid or missing session identifier."
                    });
                }

                // Retrieve the executed query result.
                var queryResult = resultStore.Get(
                    sessionId,
                    request.QueryId);

                if (queryResult is null)
                {
                    return Results.NotFound(new
                    {
                        Error = "Query result not found or expired."
                    });
                }

                logger.LogInformation(
                    "Snapshot requested. Session={SessionId} Query={QueryId} Name={SnapshotName}",
                    sessionId,
                    request.QueryId,
                    request.Name);

                // Use the API process account until authenticated
                // user identities are introduced.
                var userName = Environment.UserName;

                var user = new StorageUser(
                    userName,
                    userName);

                try
                {
                    // PaleyEngine handles URN translation, compression
                    // and persistence through StorageManager.
                    var id = engine.SaveSnapshot(
                        request.Name,
                        request.Definition,
                        request.Notes,
                        queryResult,
                        user);

                    logger.LogInformation(
                        "Snapshot saved. Id={SnapshotId} Name={SnapshotName} User={User}",
                        id,
                        request.Name,
                        user.Id);

                    return Results.Created(
                        $"/snapshots/{id}",
                        new
                        {
                            Id = id
                        });
                }
                catch (StorageManagerException ex)
                    when (ex.Message.Contains("already exists"))
                {
                    return Results.Conflict(new
                    {
                        Error = ex.Message
                    });
                }
                catch (Exception ex)
                {
                    logger.LogError(
                        ex,
                        "Failed to save Snapshot '{SnapshotName}'",
                        request.Name);

                    return Results.Problem(
                        "Unable to save the Snapshot.");
                }
            });

        // List saved Snapshots without transferring Count XML or bitmaps.
        app.MapGet(
            "/snapshots",
            (PaleyEngine engine) =>
            {
                return Results.Ok(
                    engine.ListSnapshots()
                        .Select(snapshot => new
                        {
                            snapshot.Id,
                            snapshot.Name,
                            snapshot.ModifiedAt,
                            snapshot.ModifiedBy
                        }));
            });

        // Retrieve a saved Snapshot's definition and metadata,
        // excluding its compressed bitmap.
        app.MapGet(
            "/snapshots/{id:guid}",
            (Guid id, PaleyEngine engine) =>
            {
                var snapshot = engine.GetSnapshotInfo(id);

                if (snapshot is null)
                {
                    return Results.NotFound();
                }

                return Results.Ok(snapshot);
            });
    }
}