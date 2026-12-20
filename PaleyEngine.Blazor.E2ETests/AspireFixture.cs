using Aspire.Hosting;
using Aspire.Hosting.Dotnet;
using Aspire.Hosting.Testing;

namespace PaleyEngine.Blazor.E2ETests;

public sealed class AspireFixture : IAsyncLifetime
{
    private DistributedApplication? _app;

    public string UiUrl { get; private set; } = "";

    public async ValueTask InitializeAsync()
    {
        // Locate the Million7 regression database.
        var databasePath = FindDatabasePath();

        // Create the Aspire test application.
        var builder =
            await DistributedApplicationTestingBuilder
                .CreateAsync(
                    typeof(Program),
                    []);

        // Configure the API to use Million7 instead
        // of the normal development database.
        builder.CreateResourceBuilder<DotnetProjectResource>("api")
            .WithEnvironment(
                "PaleyEngine__DatabasePath",
                databasePath);

        // Start the API and Blazor UI.
        _app = await builder.BuildAsync();

        await _app.StartAsync();

        // Wait until the UI is ready.
        using var cts =
            new CancellationTokenSource(
                TimeSpan.FromMinutes(2));

        await _app.ResourceNotifications
            .WaitForResourceHealthyAsync(
                "ui",
                cts.Token);

        // Discover the UI address.
        using var client = _app.CreateHttpClient("ui");

        UiUrl = client.BaseAddress!.ToString();
    }

    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }

    private static string FindDatabasePath()
    {
        var directory = new DirectoryInfo(
            AppContext.BaseDirectory);

        while (directory is not null)
        {
            var path = Path.Combine(
                directory.FullName,
                "RegressionTests",
                "Data",
                "Million7",
                "info.lki");

            if (File.Exists(path))
            {
                return path;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(
            "Could not locate the Million7 regression database.");
    }
}