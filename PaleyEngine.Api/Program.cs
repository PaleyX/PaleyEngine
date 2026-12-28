using PaleyEngine.Api.Endpoints;
using PaleyEngine.Api.Query;

namespace PaleyEngine.Api;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.AddServiceDefaults();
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

        app.MapQueryEndpoints();
        app.MapLibraryEndpoints();
        app.MapMetadataEndpoints();
        app.MapSnapshotEndpoints();

        app.Run();
    }
}