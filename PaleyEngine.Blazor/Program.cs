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

        builder.Services.AddHttpClient<QueryService>(
            client =>
            {
                client.BaseAddress =
                    new Uri("https://localhost:7205");
            });

        builder.Services.AddHttpClient<ProfileService>(
            client =>
            {
                client.BaseAddress =
                    new Uri("https://localhost:7205");
            });

        builder.Services.AddHttpClient<MetadataService>(
            client =>
            {
                client.BaseAddress =
                    new Uri("https://localhost:7205");
            });

        // Add services to the container.
        builder.Services.AddRazorComponents()
            .AddInteractiveServerComponents();

        // the main design canvas
        builder.Services.AddScoped<DesignerSession>();

        builder.Services.AddScoped<QueryBuilder>();
        builder.Services.AddScoped<QueryRunner>();

        builder.Services.AddScoped<BusyState>();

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

        app.Run();
    }
}
