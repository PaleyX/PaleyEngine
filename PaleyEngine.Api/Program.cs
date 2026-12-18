using System.Xml.Linq;
using PaleyEngine.Api.Query;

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