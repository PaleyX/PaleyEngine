using System.Xml.Linq;
using PaleyEngine.Api.Query;

namespace PaleyEngine.Api.Endpoints;

/// <summary>
/// Defines endpoints for query execution, profiling
/// and permanent URN export.
/// </summary>
public static class QueryEndpoints
{
    /// <summary>
    /// Registers all query-related API endpoints.
    /// </summary>
    public static void MapQueryEndpoints(this WebApplication app)
    {
        // Execute a query and retain its result for the session.
        app.MapPost(
            "/query",
            async (
                HttpRequest request,
                PaleyEngine engine,
                QueryResultStore resultStore,
                ILogger<Program> logger) =>
            {
                if (!Guid.TryParse(
                        request.Headers["X-Session-Id"].ToString(),
                        out var sessionId) ||
                    sessionId == Guid.Empty)
                {
                    return Results.BadRequest(
                        new
                        {
                            Error = "Invalid or missing session identifier."
                        });
                }

                try
                {
                    var document = await ReadQueryAsync(request);

                    logger.LogInformation(
                        "Query received. Session={SessionId}, Query={Query}",
                        sessionId,
                        document);

                    var result = engine.Execute(document);

                    var queryId =
                        resultStore.Add(
                            sessionId,
                            result);

                    logger.LogInformation(
                        "Query executed. Session={SessionId} Id={QueryId} Universe={UniverseCount} Selection={SelectionCount}",
                        sessionId,
                        queryId,
                        result.UniverseCount,
                        result.SelectionCount);

                    return Results.Ok(
                        new
                        {
                            QueryId = queryId,
                            result.UniverseCount,
                            result.SelectionCount
                        });
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Query execution failed");

                    return Results.BadRequest(
                        new
                        {
                            Error = ex.Message
                        });
                }
            });

        // Stream permanent URNs for a retained query result.
        app.MapGet(
            "/query/{queryId:guid}/urns",
            async (
                Guid queryId,
                HttpContext context,
                PaleyEngine engine,
                QueryResultStore resultStore,
                ILogger<Program> logger) =>
            {
                var request = context.Request;
                var response = context.Response;

                // Validate the session.
                if (!Guid.TryParse(
                        request.Headers["X-Session-Id"].ToString(),
                        out var sessionId) ||
                    sessionId == Guid.Empty)
                {
                    response.StatusCode =
                        StatusCodes.Status400BadRequest;
                    return;
                }

                // Retrieve the cached query result.
                var queryResult = resultStore.Get(
                    sessionId,
                    queryId);

                if (queryResult is null)
                {
                    response.StatusCode =
                        StatusCodes.Status404NotFound;
                    return;
                }

                logger.LogInformation(
                    "URN export started. Session={SessionId} Query={QueryId} Selection={SelectionCount}",
                    sessionId,
                    queryId,
                    queryResult.SelectionCount);

                // Prepare a downloadable text file.
                response.ContentType = "text/plain; charset=utf-8";

                response.Headers.ContentDisposition =
                    "attachment; filename=\"paleyengine-urns.txt\"";

                await using var writer = new StreamWriter(
                    response.Body,
                    new System.Text.UTF8Encoding(false),
                    bufferSize: 65536,
                    leaveOpen: true);

                long exportedCount = 0;

                // Stream permanent URNs directly to the response.
                foreach (var urn in engine.GetUrns(queryResult))
                {
                    context.RequestAborted.ThrowIfCancellationRequested();

                    await writer.WriteLineAsync(
                        urn.ToString(
                            System.Globalization.CultureInfo.InvariantCulture));

                    exportedCount++;
                }

                await writer.FlushAsync(
                    context.RequestAborted);

                logger.LogInformation(
                    "URN export completed. Session={SessionId} Query={QueryId} Exported={ExportedCount}",
                    sessionId,
                    queryId,
                    exportedCount);
            });

        // Profile a retained query result by attribute.
        app.MapGet(
            "/query/{queryId:guid}/profile/{attributeName}",
            (
                Guid queryId,
                string attributeName,
                HttpRequest request,
                PaleyEngine engine,
                QueryResultStore resultStore,
                ILogger<Program> logger) =>
            {
                if (!Guid.TryParse(
                        request.Headers["X-Session-Id"].ToString(),
                        out var sessionId) ||
                    sessionId == Guid.Empty)
                {
                    return Results.BadRequest(
                        new
                        {
                            Error = "Invalid or missing session identifier."
                        });
                }

                var queryResult = resultStore.Get(
                    sessionId,
                    queryId);

                if (queryResult is null)
                {
                    return Results.NotFound(
                        new
                        {
                            Error = "Query result not found or expired."
                        });
                }

                var profile = engine.Profile(
                    queryResult,
                    attributeName);

                logger.LogInformation(
                    "Profile executed. Session={SessionId} Query={QueryId} Attribute={AttributeName}",
                    sessionId,
                    queryId,
                    attributeName);

                return Results.Ok(
                    new
                    {
                        Items = profile.Items.Select(
                            item => new
                            {
                                item.Value,
                                item.Description,
                                item.Selection,
                                item.Universe
                            })
                    });
            });
    }

    /// <summary>
    /// Reads the XML query document from the request body.
    /// </summary>
    private static async Task<XDocument> ReadQueryAsync(HttpRequest request)
    {
        using var reader = new StreamReader(request.Body);

        return XDocument.Parse(
            await reader.ReadToEndAsync());
    }
}