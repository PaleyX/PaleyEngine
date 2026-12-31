using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PaleyEngine.Api.Query;
using System.Net;
using System.Text;
using System.Text.Json;
using PaleyEngine.Api.Tests.Models;

namespace PaleyEngine.Api.Tests;

public sealed class QueryEndpointTests :
    IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private readonly WebApplicationFactory<Program> _factory;

    public QueryEndpointTests(
        WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            // Override the database path in Api AppSettings
            builder.ConfigureAppConfiguration(
                (context, config) =>
                {
                    var databasePath = Path.GetFullPath(
                        Path.Combine(
                            context.HostingEnvironment.ContentRootPath,
                            "..",
                            "RegressionTests",
                            "Data",
                            "Million7",
                            "info.lki"));

                    config.AddInMemoryCollection(
                        new Dictionary<string, string?>
                        {
                            ["PaleyEngine:DatabasePath"] =
                                databasePath
                        });
                });
        });

        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task Root_endpoint_returns_ok()
    {
        var response =
            await _client.GetAsync("/", TestContext.Current.CancellationToken);

        response.StatusCode
            .Should()
            .Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Invalid_xml_returns_bad_request()
    {
        var response = await PostQueryAsync("<Count");

        response.StatusCode
            .Should()
            .Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Valid_query_returns_ok()
    {
        var xml =
            """
            <?xml version="1.0"?>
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

        var response = await PostQueryAsync(xml);

        response.StatusCode
            .Should()
            .Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Valid_query_returns_counts()
    {
        var xml =
            """
            <?xml version="1.0"?>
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

        var response = await PostQueryAsync(xml);

        response.StatusCode
            .Should()
            .Be(HttpStatusCode.OK);

        var result =
            await response.Content
                .ReadFromJsonAsync<QueryResponse>(cancellationToken: TestContext.Current.CancellationToken);

        result.Should().NotBeNull();

        result.UniverseCount
            .Should()
            .BeGreaterThan(0);

        result.SelectionCount
            .Should()
            .BeGreaterThan(0);
    }

    [Fact]
    public async Task Missing_session_returns_bad_request()
    {
        using var content = new StringContent(
            "<Count />",
            Encoding.UTF8,
            "application/xml");

        using var response =
            await _client.PostAsync("/query", content, TestContext.Current.CancellationToken);

        response.StatusCode
            .Should()
            .Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Query_results_are_isolated_by_session()
    {
        var xml =
            """
            <?xml version="1.0"?>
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

        var sessionA = Guid.NewGuid();
        var sessionB = Guid.NewGuid();

        var store = _factory.Services
            .GetRequiredService<QueryResultStore>();

        async Task<Guid> Execute(Guid sessionId)
        {
            using var response =
                await PostQueryAsync(xml, sessionId);

            response.StatusCode
                .Should()
                .Be(HttpStatusCode.OK);

            using var document =
                JsonDocument.Parse(
                    await response.Content.ReadAsStringAsync());

            return document.RootElement
                .GetProperty("queryId")
                .GetGuid();
        }

        // First query for session A.
        var queryA1 = await Execute(sessionA);

        store.Get(sessionA, queryA1)
            .Should()
            .NotBeNull();

        // Independent query for session B.
        var queryB = await Execute(sessionB);

        store.Get(sessionB, queryB)
            .Should()
            .NotBeNull();

        // Replace session A's query.
        var queryA2 = await Execute(sessionA);

        queryA2.Should().NotBe(queryA1);

        // Old result must no longer be available.
        store.Get(sessionA, queryA1)
            .Should()
            .BeNull();

        // New result must be available.
        store.Get(sessionA, queryA2)
            .Should()
            .NotBeNull();

        // Session B must remain unaffected.
        store.Get(sessionB, queryB)
            .Should()
            .NotBeNull();
    }

    [Fact]
    public async Task Profile_returns_expected_counts()
    {
        var xml =
            """
        <?xml version="1.0"?>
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

        var sessionId = Guid.NewGuid();

        // Execute the query.
        using var queryResponse =
            await PostQueryAsync(xml, sessionId);

        queryResponse.StatusCode
            .Should()
            .Be(HttpStatusCode.OK);

        using var queryDocument =
            JsonDocument.Parse(
                await queryResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        var queryId =
            queryDocument.RootElement
                .GetProperty("queryId")
                .GetGuid();

        var selectionCount =
            queryDocument.RootElement
                .GetProperty("selectionCount")
                .GetInt64();

        // Profile the retained selection.
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/query/{queryId}/profile/Newspaper");

        request.Headers.Add(
            "X-Session-Id",
            sessionId.ToString());

        using var response =
            await _client.SendAsync(request, TestContext.Current.CancellationToken);

        response.StatusCode
            .Should()
            .Be(HttpStatusCode.OK);

        using var document =
            JsonDocument.Parse(
                await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        var items =
            document.RootElement
                .GetProperty("items")
                .EnumerateArray()
                .ToList();

        items.Should().NotBeEmpty();

        // Find the value used in the query.
        var item = items.Single(
            i => i.GetProperty("value")
                .GetString() == "1");

        var selection =
            item.GetProperty("selection").GetInt64();

        var universe =
            item.GetProperty("universe").GetInt64();

        selection.Should().Be(selectionCount);

        universe.Should().BeGreaterThanOrEqualTo(
            selection);
    }

    [Fact]
    public async Task Profile_with_superseded_query_returns_not_found()
    {
        var xml =
            """
            <?xml version="1.0"?>
            <Count date="x" ver="y" lev="individuals">
                <generator>ApiTests</generator>
                <database>Million7</database>
                <selection />
            </Count>
            """;

        var sessionId = Guid.NewGuid();

        // Execute the first query.
        using var firstResponse =
            await PostQueryAsync(xml, sessionId);

        firstResponse.StatusCode
            .Should()
            .Be(HttpStatusCode.OK);

        using var document =
            JsonDocument.Parse(
                await firstResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        var firstQueryId =
            document.RootElement
                .GetProperty("queryId")
                .GetGuid();

        // Execute another query in the same session.
        using var secondResponse =
            await PostQueryAsync(xml, sessionId);

        secondResponse.StatusCode
            .Should()
            .Be(HttpStatusCode.OK);

        // Attempt to profile the first query.
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/query/{firstQueryId}/profile/Newspaper");

        request.Headers.Add(
            "X-Session-Id",
            sessionId.ToString());

        using var response =
            await _client.SendAsync(request, TestContext.Current.CancellationToken);

        response.StatusCode
            .Should()
            .Be(HttpStatusCode.NotFound);
    }

    private async Task<HttpResponseMessage> PostQueryAsync(
        string xml,
        Guid? sessionId = null)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/query");

        request.Content = new StringContent(
            xml,
            Encoding.UTF8,
            "application/xml");

        request.Headers.Add(
            "X-Session-Id",
            (sessionId ?? Guid.NewGuid()).ToString());

        return await _client.SendAsync(request);
    }

    [Fact]
    public async Task Urn_export_returns_expected_number_of_urns()
    {
        var xml =
            """
        <?xml version="1.0"?>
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

        var sessionId = Guid.NewGuid();

        // Execute the query.
        using var queryResponse =
            await PostQueryAsync(xml, sessionId);

        queryResponse.StatusCode
            .Should()
            .Be(HttpStatusCode.OK);

        using var queryDocument =
            JsonDocument.Parse(
                await queryResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        var queryId =
            queryDocument.RootElement
                .GetProperty("queryId")
                .GetGuid();

        var selectionCount =
            queryDocument.RootElement
                .GetProperty("selectionCount")
                .GetInt64();

        // Request the URN export.
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/query/{queryId}/urns");

        request.Headers.Add(
            "X-Session-Id",
            sessionId.ToString());

        using var response =
            await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, TestContext.Current.CancellationToken);

        response.StatusCode
            .Should()
            .Be(HttpStatusCode.OK);

        response.Content.Headers.ContentType!
            .MediaType
            .Should()
            .Be("text/plain");

        // Read the response incrementally.
        await using var stream =
            await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken);

        using var reader = new StreamReader(stream);

        long urnCount = 0;

        while (await reader.ReadLineAsync(TestContext.Current.CancellationToken) is { } line)
        {
            // Every line must contain a valid permanent URN.
            long.TryParse(line, out var urn)
                .Should()
                .BeTrue();

            urn.Should().BeGreaterThanOrEqualTo(0);

            urnCount++;
        }

        // Every selected record must have been exported.
        urnCount.Should().Be(selectionCount);
    }
}