using PaleyEngine.Blazor.Components;
using PaleyEngine.Blazor.Designer;
using PaleyEngine.Blazor.Services;
using PaleyEngine.Blazor.Tools;

namespace PaleyEngine.Blazor;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        var apiAddress = builder.Configuration[
                   "PaleyEngineApi:BaseAddress"]
                   ?? throw new InvalidOperationException(
                        "PaleyEngine API address is not configured.");

        var apiUri = new Uri(apiAddress);

        builder.Services.AddHttpClient<QueryService>(
            client => client.BaseAddress = apiUri);

        builder.Services.AddHttpClient<ProfileService>(
            client => client.BaseAddress = apiUri);

        builder.Services.AddHttpClient<MetadataService>(
            client => client.BaseAddress = apiUri);

        builder.Services.AddHttpClient<UrnService>(
            client => client.BaseAddress = apiUri);

        builder.Services.AddHttpClient<LibraryService>(
            client => client.BaseAddress = apiUri);

        builder.Services.AddHttpClient<SnapshotService>(
            client => client.BaseAddress = apiUri);

        // Add services to the container.
        builder.Services.AddRazorComponents()
            .AddInteractiveServerComponents();

        // the main design canvas
        builder.Services.AddScoped<DesignerSession>();

        builder.Services.AddScoped<QueryBuilder>();
        builder.Services.AddScoped<QueryRunner>();

        builder.Services.AddScoped<BusyState>();

        // Shared by Blazor circuits and browser download requests.
        //
        // Singleton is important because a browser download creates
        // a separate HTTP request with its own dependency injection scope.
        builder.Services.AddSingleton<UrnDownloadTicketStore>();

        var app = builder.Build();

        // Configure the HTTP request pipeline.
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Error");
            // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
            app.UseHsts();
        }

        app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
        app.UseHttpsRedirection();

        app.MapStaticAssets();
        app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode();

        app.MapGet(
            "/download/urns/{ticketId:guid}",
            async (
                Guid ticketId,
                HttpContext context,
                UrnDownloadTicketStore ticketStore,
                UrnService urnService) =>
            {
                // A download is a separate HTTP request from the
                // interactive Blazor circuit.
                //
                // The ticket identifies the session and cached query
                // without exposing those identifiers in the URL.

                if (!ticketStore.TryConsume(
                        ticketId,
                        out var ticket) ||
                    ticket is null)
                {
                    context.Response.StatusCode =
                        StatusCodes.Status404NotFound;

                    return;
                }

                // Ask the API to stream the permanent URNs.
                // ResponseHeadersRead means we don't buffer the file.
                using var apiResponse = await urnService.GetUrnsAsync(
                    ticket.QueryId,
                    ticket.SessionId,
                    context.RequestAborted);

                // Tell the browser to download the response as a file.
                context.Response.ContentType =
                    "text/plain; charset=utf-8";

                context.Response.Headers.ContentDisposition =
                    "attachment; filename=\"paleyengine-urns.txt\"";

                // Read the API response as a stream.
                await using var source =
                    await apiResponse.Content.ReadAsStreamAsync(
                        context.RequestAborted);

                // Copy progressively to the browser response.
                // No temporary file or giant memory buffer is needed.
                await source.CopyToAsync(
                    context.Response.Body,
                    context.RequestAborted);
            });

        app.Run();
    }
}
