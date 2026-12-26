using PaleyEngine.Api.Query;
using PaleyEngine.Api.Snapshots;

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

                // Snapshot persistence will be implemented next.
                return Results.StatusCode(
                    StatusCodes.Status501NotImplemented);
            });
    }
}