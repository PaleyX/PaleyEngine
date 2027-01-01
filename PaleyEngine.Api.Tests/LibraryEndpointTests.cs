using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Text.Json;
using System.Xml.Linq;

namespace PaleyEngine.Api.Tests;

/// <summary>
/// Integration tests for the Library API endpoints.
///
/// Each test uses an isolated copy of the Million7 database
/// metadata so that Library storage never modifies the
/// original regression database.
/// </summary>
public sealed class LibraryEndpointTests : IDisposable
{
    private readonly string _testDirectory;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public LibraryEndpointTests()
    {
        // Locate the original Million7 database metadata.
        var sourceDirectory = Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                "..",
                "..",
                "..",
                "..",
                "RegressionTests",
                "Data",
                "Million7"));

        // Create a unique directory for this test instance.
        _testDirectory = Path.Combine(
            Path.GetTempPath(),
            $"PaleyEngine_ApiTests_{Guid.NewGuid():N}");

        Directory.CreateDirectory(_testDirectory);

        // Copy only the database metadata files.
        // The bitmap files remain in their original location.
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

        // Modify the copied info.lki so its data-file references
        // still point to the original Million7 directory.
        var infoPath = Path.Combine(
            _testDirectory,
            "info.lki");

        var document = XDocument.Load(infoPath);

        foreach (var elementName in new[]
        {
            "DataFile",
            "PermTemp",
            "TempPerm"
        })
        {
            var element = document.Root!.Element(elementName);

            if (element is null)
            {
                throw new InvalidOperationException(
                    $"Missing database information: {elementName}");
            }

            element.Value = Path.Combine(
                sourceDirectory,
                element.Value);
        }

        document.Save(infoPath);

        // Configure the API to use our temporary database.
        // The production database remains untouched.
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration(
                    (context, config) =>
                    {
                        config.AddInMemoryCollection(
                            new Dictionary<string, string?>
                            {
                                ["PaleyEngine:DatabasePath"] =
                                    infoPath
                            });
                    });
            });

        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task SaveLibrary_ReturnsCreated()
    {
        // Arrange: prepare a valid Library definition.
        var request = new
        {
            Name = "Test Library",
            definition =
            """
            <Library ver="1.0">
                <generator>PaleyEngine.Blazor</generator>
                <selection />
            </Library>
            """,
            Notes = "Created by API integration test"
        };

        // Act: save the Library through the HTTP API.
        using var response = await _client.PostAsJsonAsync("/libraries", request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert: the API should return HTTP 201.
        response.StatusCode
            .Should()
            .Be(HttpStatusCode.Created);

        // Verify the returned Library identifier.
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        var id = document.RootElement
            .GetProperty("id")
            .GetGuid();

        id.Should().NotBe(Guid.Empty);

        // Verify that the SQLite database was created
        // alongside our temporary bitmap database metadata.
        var libraryDatabasePath = Path.Combine(
            _testDirectory,
            "libraries.db");

        File.Exists(libraryDatabasePath)
            .Should()
            .BeTrue();

        // Verify the Location header identifies the new Library.
        response.Headers.Location!
            .ToString()
            .Should()
            .Be($"/libraries/{id}");
    }

    [Fact]
    public async Task SaveLibrary_DuplicateNameReturnsConflict()
    {
        // Arrange: save the first Library.
        var firstRequest = new
        {
            Name = "Test Library",
            definition =
            """
            <Library ver="1.0">
                <generator>PaleyEngine.Blazor</generator>
                <selection />
            </Library>
            """,
            Notes = "Original Library"
        };

        using var firstResponse =
            await _client.PostAsJsonAsync("/libraries", firstRequest, cancellationToken: TestContext.Current.CancellationToken);

        firstResponse.StatusCode
            .Should()
            .Be(HttpStatusCode.Created);

        // Attempt to save another Library with the same
        // name but different capitalisation.
        var duplicateRequest = new
        {
            Name = "test library",
            Definition =
                """
                <Library ver="1.0">
                    <generator>PaleyEngine.Blazor</generator>
                    <selection />
                </Library>
                """,
            Notes = "Duplicate Library"
        };

        using var duplicateResponse =
            await _client.PostAsJsonAsync("/libraries", duplicateRequest, cancellationToken: TestContext.Current.CancellationToken);

        // The API should translate the StorageManager
        // exception into HTTP 409 Conflict.
        duplicateResponse.StatusCode
            .Should()
            .Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task SaveLibrary_EmptyNameReturnsBadRequest()
    {
        // Arrange: supply a blank Library name.
        var request = new
        {
            Name = "   ",
            Definition = "<selection />",
            Notes = "Invalid Library"
        };

        // Act.
        using var response = await _client.PostAsJsonAsync("/libraries", request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert: validation should reject the request.
        response.StatusCode
            .Should()
            .Be(HttpStatusCode.BadRequest);

        // No Library operation should have occurred,
        // so SQLite storage should not have been created.
        var libraryDatabasePath = Path.Combine(
            _testDirectory,
            "libraries.db");

        File.Exists(libraryDatabasePath)
            .Should()
            .BeFalse();
    }

    [Fact]
    public async Task GetLibrary_ExistingLibraryReturnsDefinition()
    {
        // Arrange: save a Library with known XML and notes.
        const string definition =
            """
        <Library ver="1.0">
            <generator>PaleyEngine.Blazor</generator>
            <selection />
        </Library>
        """;

        var request = new
        {
            Name = "Retrievable Library",
            Definition = definition,
            Notes = "Library retrieval test"
        };

        using var saveResponse = await _client.PostAsJsonAsync(
            "/libraries",
            request,
            cancellationToken: TestContext.Current.CancellationToken);

        saveResponse.StatusCode
            .Should()
            .Be(HttpStatusCode.Created);

        using var saved = JsonDocument.Parse(
            await saveResponse.Content.ReadAsStringAsync(
                TestContext.Current.CancellationToken));

        var id = saved.RootElement
            .GetProperty("id")
            .GetGuid();

        // Act: retrieve the saved Library.
        using var response = await _client.GetAsync(
            $"/libraries/{id}",
            TestContext.Current.CancellationToken);

        // Assert.
        response.StatusCode
            .Should()
            .Be(HttpStatusCode.OK);

        using var retrieved = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(
                TestContext.Current.CancellationToken));

        var library = retrieved.RootElement;

        library.GetProperty("id").GetGuid()
            .Should().Be(id);

        library.GetProperty("name").GetString()
            .Should().Be("Retrievable Library");

        library.GetProperty("definition").GetString()
            .Should().Be(definition);

        library.GetProperty("notes").GetString()
            .Should().Be("Library retrieval test");
    }

    [Fact]
    public async Task GetLibrary_UnknownLibraryReturnsNotFound()
    {
        // Arrange.
        var id = Guid.NewGuid();

        // Act.
        using var response = await _client.GetAsync(
            $"/libraries/{id}",
            TestContext.Current.CancellationToken);

        // Assert.
        response.StatusCode
            .Should()
            .Be(HttpStatusCode.NotFound);
    }

    /// <summary>
    /// Releases the HTTP client and test host before removing
    /// the temporary database directory.
    /// </summary>
    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();

        if (Directory.Exists(_testDirectory))
        {
            Directory.Delete(
                _testDirectory,
                recursive: true);
        }
    }
}