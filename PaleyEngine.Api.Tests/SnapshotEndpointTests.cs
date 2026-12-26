using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Net.Http.Json;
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
    public async Task SaveSnapshot_ValidQueryReachesPersistenceBoundary()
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
            await _client.SendAsync(queryRequest);

        queryResponse.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        // Retrieve the retained query identifier.
        using var document = JsonDocument.Parse(
            await queryResponse.Content.ReadAsStringAsync());

        var queryId = document.RootElement
            .GetProperty("queryId")
            .GetGuid();

        // Attempt to save the executed result.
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

        // Persistence is not implemented yet.
        // HTTP 501 proves the request passed validation
        // and successfully retrieved the retained query.
        response.StatusCode.Should()
            .Be(HttpStatusCode.NotImplemented);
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