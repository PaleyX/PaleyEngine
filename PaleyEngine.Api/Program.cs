using System.Xml.Linq;
using PaleyEngine.Api.Query;
using PaleyEngine.Api.Libraries;
using PaleyEngine.StorageManager;

namespace PaleyEngine.Api;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddAuthorization();
        builder.Services.AddOpenApi();
        builder.Services.AddEndpointsApiExplorer();

        //TODO - use these to cache QueryResult 
        builder.Services.AddMemoryCache();
        builder.Services.AddSingleton<QueryResultStore>();

        builder.Services.AddSingleton(provider =>
        {
            var environment =
                provider.GetRequiredService<IHostEnvironment>();

            var configuredPath =
                builder.Configuration["PaleyEngine:DatabasePath"]
                ?? throw new InvalidOperationException(
                    "PaleyEngine database path is not configured.");

            var databasePath =
                Path.GetFullPath(
                    Path.Combine(
                        environment.ContentRootPath,
                        configuredPath));

            return new PaleyEngine(databasePath);
        });

        var app = builder.Build();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        app.UseHttpsRedirection();

        app.UseAuthorization();

        app.MapGet(
            "/",
            () => Results.Ok(
                new
                {
                    Service = "PaleyEngine API",
                    Status = "Running"
                }));

        app.MapPost(
            "/query",
            async (HttpRequest request,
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
                        "Query received. Session={SessionId}",
                        sessionId);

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
            response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        // Retrieve the cached query result.
        var queryResult = resultStore.Get(
            sessionId,
            queryId);

        if (queryResult is null)
        {
            response.StatusCode = StatusCodes.Status404NotFound;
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

        app.MapGet(
            "/query/{queryId:guid}/profile/{attributeName}",
            (Guid queryId,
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

                var queryResult = resultStore.Get(sessionId, queryId);

                if (queryResult is null)
                {
                    return Results.NotFound(
                        new
                        {
                            Error = "Query result not found or expired."
                        });
                }

                var profile =
                    engine.Profile(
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

        // Saves a new Library in the SQLite database associated
        // with the currently opened bitmap database.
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

                // For now, identify the account running the API.
                // Authenticated user identities can be introduced later.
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
                    // A Library with this name already exists.
                    // StorageManager handles the underlying database details.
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


        app.MapGet(
            "/filters",
            (PaleyEngine engine) => engine.GetFilters());

        app.Run();
    }

    private static async Task<XDocument> ReadQueryAsync(HttpRequest request)
    {
        using var reader = new StreamReader(request.Body);

        return XDocument.Parse(await reader.ReadToEndAsync());
    }
}