using Aspire.Hosting;
using Aspire.Hosting.Dotnet;
using Aspire.Hosting.Testing;
using System.Xml.Linq;

namespace PaleyEngine.Blazor.E2ETests;

/// <summary>
/// Starts the Aspire application for end-to-end tests.
///
/// Uses an isolated copy of the Million7 database metadata.
/// Bitmap data remains in its original location, while
/// writable Library storage is created in a temporary directory.
/// </summary>
public sealed class AspireFixture : IAsyncLifetime
{
    private DistributedApplication? _app;
    private string? _testDirectory;

    public string UiUrl { get; private set; } = "";

    public async ValueTask InitializeAsync()
    {
        // Locate the original Million7 regression database.
        var sourceInfoPath = FindDatabasePath();

        var sourceDirectory =
            Path.GetDirectoryName(sourceInfoPath)
            ?? throw new InvalidOperationException(
                "Cannot determine Million7 database directory.");

        // Create an isolated directory for this test run.
        _testDirectory = Path.Combine(
            Path.GetTempPath(),
            $"PaleyEngine_E2E_{Guid.NewGuid():N}");

        Directory.CreateDirectory(_testDirectory);

        // Copy only the database metadata files.
        // The bitmap data files remain untouched.
        foreach (var filename in new[]
        {
            "info.lki",
            "attributes.lki",
            "values.lki"
        })
        {
            File.Copy(
                Path.Combine(sourceDirectory, filename),
                Path.Combine(_testDirectory, filename));
        }

        // Modify the copied info.lki so its bitmap file
        // references point to the original Million7 directory.
        var testInfoPath = Path.Combine(
            _testDirectory,
            "info.lki");

        var document = XDocument.Load(testInfoPath);

        foreach (var elementName in new[]
        {
            "DataFile",
            "PermTemp",
            "TempPerm"
        })
        {
            var element = document.Root?.Element(elementName)
                ?? throw new InvalidOperationException(
                    $"Missing database information: {elementName}");

            element.Value = Path.Combine(
                sourceDirectory,
                element.Value);
        }

        document.Save(testInfoPath);

        // Create the Aspire test application.
        var builder =
            await DistributedApplicationTestingBuilder
                .CreateAsync(
                    typeof(Program),
                    []);

        // Configure the API to use our temporary database
        // definition rather than the original Million7 directory.
        builder.CreateResourceBuilder<DotnetProjectResource>("api")
            .WithEnvironment(
                "PaleyEngine__DatabasePath",
                testInfoPath);

        // Start the API and Blazor UI.
        _app = await builder.BuildAsync();

        await _app.StartAsync();

        // Wait until the UI is healthy.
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
        // Stop the application before removing its database.
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }

        // Remove all temporary metadata and Library storage.
        if (_testDirectory is not null &&
            Directory.Exists(_testDirectory))
        {
            Directory.Delete(
                _testDirectory,
                recursive: true);
        }
    }

    /// <summary>
    /// Locates the original Million7 database definition
    /// by searching upwards from the test output directory.
    /// </summary>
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