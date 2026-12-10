using System.Net;
using System.Net.Http.Json;
using System.Text;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using PaleyEngine.Api.Tests.Models;

namespace PaleyEngine.Api.Tests;

public sealed class QueryEndpointTests :
    IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public QueryEndpointTests(
        WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Root_endpoint_returns_ok()
    {
        var response =
            await _client.GetAsync("/");

        response.StatusCode
            .Should()
            .Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Invalid_xml_returns_bad_request()
    {
        var content =
            new StringContent(
                "<Count",
                Encoding.UTF8,
                "application/xml");

        var response =
            await _client.PostAsync(
                "/query",
                content);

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

        var content =
            new StringContent(
                xml,
                Encoding.UTF8,
                "application/xml");

        var response =
            await _client.PostAsync(
                "/query",
                content);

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

        var content =
            new StringContent(
                xml,
                Encoding.UTF8,
                "application/xml");

        var response =
            await _client.PostAsync(
                "/query",
                content);

        response.StatusCode
            .Should()
            .Be(HttpStatusCode.OK);

        var result =
            await response.Content
                .ReadFromJsonAsync<QueryResponse>();

        result.Should().NotBeNull();

        result!.UniverseCount
            .Should()
            .BeGreaterThan(0);

        result.SelectionCount
            .Should()
            .BeGreaterThan(0);
    }
}