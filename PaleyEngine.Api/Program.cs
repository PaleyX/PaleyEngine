using System.Xml.Linq;
using PaleyEngine.Api;

namespace PaleyEngine.Api;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddAuthorization();

        builder.Services.AddOpenApi();

        builder.Services.AddEndpointsApiExplorer();

        builder.Services.AddSingleton(provider =>
        {
            var databasePath =
                builder.Configuration["PaleyEngine:DatabasePath"]
                ?? throw new InvalidOperationException(
                    "PaleyEngine database path is not configured.");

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
            async (HttpRequest request, PaleyEngine engine) =>
            {
                try
                {
                    var document = await ReadQueryAsync(request);

                    var result = engine.Execute(document);

                    return Results.Ok(
                        new
                        {
                            result.UniverseCount,
                            result.SelectionCount
                        });
                }
                catch (Exception ex)
                {
                    return Results.BadRequest(
                        new
                        {
                            Error = ex.Message
                        });
                }
            });

        app.Run();
    }

    static async Task<XDocument> ReadQueryAsync(HttpRequest request)
    {
        using var reader = new StreamReader(request.Body);

        return XDocument.Parse(await reader.ReadToEndAsync());
    }
}