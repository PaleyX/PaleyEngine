using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

namespace PaleyEngine.Api.Tests;

/// <summary>
/// Integration tests for Snapshot API endpoints.
///
/// Each test uses an isolated copy of the Million7 database
/// metadata, leaving the original database untouched.
/// </summary>
public sealed class SnapshotEndpointTests : IDisposable
{
    private readonly string _testDirectory;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public SnapshotEndpointTests()
    {
        // Locate the Million7 test database.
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

        // Create an isolated database directory.
        _testDirectory = Path.Combine(
            Path.GetTempPath(),
            $"PaleyEngine_SnapshotTests_{Guid.NewGuid():N}");

        Directory.CreateDirectory(_testDirectory);

        // Copy database metadata only.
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

        var infoPath = Path.Combine(
            _testDirectory,
            "info.lki");

        // Keep bitmap files in their original location.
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

        // Configure the API to use our isolated database.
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
    public async Task SaveSnapshot_MissingNameReturnsBadRequest()
    {
        var request = new
        {
            Name = " ",
            Definition = ValidQueryXml,
            Notes = "Test",
            QueryId = Guid.NewGuid()
        };

        using var response = await PostSnapshotAsync(
            request,
            Guid.NewGuid());

        response.StatusCode.Should()
            .Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task SaveSnapshot_MissingDefinitionReturnsBadRequest()
    {
        var request = new
        {
            Name = "Test Snapshot",
            Definition = "",
            Notes = "Test",
            QueryId = Guid.NewGuid()
        };

        using var response = await PostSnapshotAsync(
            request,
            Guid.NewGuid());

        response.StatusCode.Should()
            .Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task SaveSnapshot_MissingSessionReturnsBadRequest()
    {
        var request = new
        {
            Name = "Test Snapshot",
            Definition = ValidQueryXml,
            Notes = "Test",
            QueryId = Guid.NewGuid()
        };

        using var response = await PostSnapshotAsync(
            request,
            null);

        response.StatusCode.Should()
            .Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task SaveSnapshot_UnknownQueryReturnsNotFound()
    {
        var request = new
        {
            Name = "Test Snapshot",
            Definition = ValidQueryXml,
            Notes = "Test",
            QueryId = Guid.NewGuid()
        };

        using var response = await PostSnapshotAsync(
            request,
            Guid.NewGuid());

        response.StatusCode.Should()
            .Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SaveSnapshot_ValidQueryReturnsCreated()
    {
        var sessionId = Guid.NewGuid();

        // Execute a query in the current session.
        using var queryRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "/query");

        queryRequest.Headers.Add(
            "X-Session-Id",
            sessionId.ToString());

        queryRequest.Content = new StringContent(
            ValidQueryXml,
            Encoding.UTF8,
            "application/xml");

        using var queryResponse =
            await _client.SendAsync(queryRequest, TestContext.Current.CancellationToken);

        queryResponse.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        // Retrieve the retained query identifier.
        using var document = JsonDocument.Parse(
            await queryResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        var queryId = document.RootElement
            .GetProperty("queryId")
            .GetGuid();

        // The Snapshot must preserve the executed selection count.
        var selectionCount = document.RootElement
            .GetProperty("selectionCount")
            .GetInt64();

        // Save the executed result.
        var request = new
        {
            Name = "Test Snapshot",
            Definition = ValidQueryXml,
            Notes = "Created by API test",
            QueryId = queryId
        };

        using var response = await PostSnapshotAsync(
            request,
            sessionId);

        response.StatusCode.Should()
            .Be(HttpStatusCode.Created);

        // Read the identifier assigned to the Snapshot.
        using var savedDocument = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        var snapshotId = savedDocument.RootElement
            .GetProperty("id")
            .GetGuid();

        snapshotId.Should().NotBe(Guid.Empty);

        // Verify that the Snapshot appears in the listing.
        using var listResponse =
            await _client.GetAsync("/snapshots", TestContext.Current.CancellationToken);

        listResponse.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        using var listDocument = JsonDocument.Parse(
            await listResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        var snapshots = listDocument.RootElement
            .EnumerateArray()
            .ToList();

        snapshots.Should().ContainSingle();

        var snapshot = snapshots.Single();

        snapshot.GetProperty("id").GetGuid()
            .Should().Be(snapshotId);

        snapshot.GetProperty("name").GetString()
            .Should().Be("Test Snapshot");

        // Listings must not expose Count XML or bitmap data.
        snapshot.TryGetProperty("definition", out _)
            .Should().BeFalse();

        snapshot.TryGetProperty("bitmap", out _)
            .Should().BeFalse();

        // Retrieve the complete Snapshot information.
        using var infoResponse = await _client.GetAsync(
            $"/snapshots/{snapshotId}",
            TestContext.Current.CancellationToken);

        infoResponse.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        using var infoDocument = JsonDocument.Parse(
            await infoResponse.Content.ReadAsStringAsync(
                TestContext.Current.CancellationToken));

        var info = infoDocument.RootElement;

        // Verify identity and saved definition.
        info.GetProperty("id").GetGuid()
            .Should().Be(snapshotId);

        info.GetProperty("name").GetString()
            .Should().Be("Test Snapshot");

        info.GetProperty("definition").GetString()
            .Should().Be(ValidQueryXml);

        info.GetProperty("notes").GetString()
            .Should().Be("Created by API test");

        // The persisted count must match the original query result.
        info.GetProperty("count").GetInt64()
            .Should().Be(selectionCount);

        // Creation and modification metadata must be available.
        info.TryGetProperty("createdAt", out _)
            .Should().BeTrue();

        info.TryGetProperty("createdBy", out _)
            .Should().BeTrue();

        info.TryGetProperty("modifiedAt", out _)
            .Should().BeTrue();

        info.TryGetProperty("modifiedBy", out _)
            .Should().BeTrue();

        // Snapshot information must never expose bitmap data.
        info.TryGetProperty("bitmap", out _)
            .Should().BeFalse();
    }

    /// <summary>
    /// A request for a nonexistent Snapshot must return HTTP 404.
    /// </summary>
    [Fact]
    public async Task GetSnapshotInfo_WhenMissing_ReturnsNotFound()
    {
        var id = Guid.NewGuid();

        using var response = await _client.GetAsync(
            $"/snapshots/{id}",
            TestContext.Current.CancellationToken);

        response.StatusCode.Should()
            .Be(HttpStatusCode.NotFound);
    }


    /// <summary>
    /// Verifies that a Snapshot saved through the API can be
    /// referenced and executed through the same API.
    ///
    /// The restored selection must match the original query.
    /// </summary>
    [Fact]
    public async Task ExecuteSnapshotReference_MatchesOriginalQuery()
    {
        var sessionId = Guid.NewGuid();

        // Execute the original Newspaper selection.
        using var originalResponse = await ExecuteQueryAsync(
            ValidQueryXml,
            sessionId);

        originalResponse.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        using var originalDocument = JsonDocument.Parse(
            await originalResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        var originalResult = originalDocument.RootElement;

        var queryId = originalResult
            .GetProperty("queryId")
            .GetGuid();

        var originalUniverse = originalResult
            .GetProperty("universeCount")
            .GetInt64();

        var originalSelection = originalResult
            .GetProperty("selectionCount")
            .GetInt64();

        queryId.Should().NotBe(Guid.Empty);

        // Ensure the original query selected a meaningful
        // subset rather than an empty or universal selection.
        originalSelection.Should().BeGreaterThan(0);
        originalSelection.Should().BeLessThan(originalUniverse);

        // Save the executed result as a Snapshot.
        var saveRequest = new
        {
            Name = "Newspaper Snapshot",
            Definition = ValidQueryXml,
            Notes = "Snapshot execution integration test",
            QueryId = queryId
        };

        using var saveResponse = await PostSnapshotAsync(
            saveRequest,
            sessionId);

        saveResponse.StatusCode.Should()
            .Be(HttpStatusCode.Created);

        using var savedDocument = JsonDocument.Parse(
            await saveResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        var snapshotId = savedDocument.RootElement
            .GetProperty("id")
            .GetGuid();

        snapshotId.Should().NotBe(Guid.Empty);

        // Construct a Count query referencing the saved
        // Snapshot rather than the original Attribute.
        var snapshotQuery = new XDocument(
            new XElement(
                "Count",
                new XAttribute("date", "x"),
                new XAttribute("ver", "y"),
                new XAttribute("lev", "individuals"),
                new XElement("generator", "ApiTests"),
                new XElement("database", "Million7"),
                new XElement(
                    "selection",
                    new XElement(
                        "snapshot",
                        new XAttribute("id", snapshotId),
                        new XAttribute("name", "Newspaper Snapshot"),
                        new XAttribute("l", "0"),
                        new XAttribute("t", "0")))));

        // Execute the saved Snapshot through the API.
        using var snapshotResponse = await ExecuteQueryAsync(
            snapshotQuery.ToString(),
            sessionId);

        snapshotResponse.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        using var snapshotDocument = JsonDocument.Parse(
            await snapshotResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        var snapshotResult = snapshotDocument.RootElement;

        var restoredUniverse = snapshotResult
            .GetProperty("universeCount")
            .GetInt64();

        var restoredSelection = snapshotResult
            .GetProperty("selectionCount")
            .GetInt64();

        // The Snapshot must reproduce the original selection.
        restoredUniverse.Should()
            .Be(originalUniverse);

        restoredSelection.Should()
            .Be(originalSelection);

        // The second execution should have its own query ID.
        snapshotResult.GetProperty("queryId")
            .GetGuid()
            .Should().NotBe(Guid.Empty);
    }

    /// <summary>
    /// Verifies that listing Snapshots returns an empty collection
    /// when no Snapshots have been saved.
    ///
    /// The API must return HTTP 200 with an empty JSON array.
    /// </summary>
    [Fact]
    public async Task ListSnapshots_WhenEmpty_ReturnsEmptyArray()
    {
        using var response = await _client.GetAsync("/snapshots", TestContext.Current.CancellationToken);

        response.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        var snapshots =
            await response.Content.ReadFromJsonAsync<
                List<JsonElement>>(cancellationToken: TestContext.Current.CancellationToken);

        snapshots.Should().NotBeNull();
        snapshots.Should().BeEmpty();
    }

    /// <summary>
    /// Executes Count XML using the supplied session identifier.
    /// </summary>
    private async Task<HttpResponseMessage> ExecuteQueryAsync(
        string xml,
        Guid sessionId)
    {
        using var message = new HttpRequestMessage(
            HttpMethod.Post,
            "/query");

        message.Headers.Add(
            "X-Session-Id",
            sessionId.ToString());

        message.Content = new StringContent(
            xml,
            Encoding.UTF8,
            "application/xml");

        return await _client.SendAsync(message);
    }

    /// <summary>
    /// Posts a Snapshot request with an optional session header.
    /// </summary>
    private async Task<HttpResponseMessage> PostSnapshotAsync(
        object request,
        Guid? sessionId)
    {
        using var message = new HttpRequestMessage(
            HttpMethod.Post,
            "/snapshots");

        if (sessionId.HasValue)
        {
            message.Headers.Add(
                "X-Session-Id",
                sessionId.Value.ToString());
        }

        message.Content = JsonContent.Create(request);

        return await _client.SendAsync(message);
    }

    /// <summary>
    /// A valid Count query against Million7.
    /// </summary>
    private const string ValidQueryXml =
        """
        <Count date="x" ver="y" lev="individuals">
            <generator>ApiTests</generator>
            <database>Million7</database>
            <selection>
                <attr lev=""
                      l="0"
                      t="0"
                      op="="
                      id="Newspaper">
                    <value>1</value>
                </attr>
            </selection>
        </Count>
        """;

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