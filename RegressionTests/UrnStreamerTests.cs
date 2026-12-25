using LegacyCode;
using PaleyEngine;
using PaleyEngine.Database;

namespace RegressionTests;

public sealed class UrnStreamerTests(DatabaseFixture fixture)
    : IClassFixture<DatabaseFixture>
{
    private readonly PaleyEngine.PaleyEngine _engine =
        fixture.PaleyEngine;

    private readonly PaleyDatabase _database = new(
        Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                "..",
                "..",
                "..",
                "Data",
                "Million7",
                "info.lki")));

    [Theory]
    [InlineData("1")]
    [InlineData("2")]
    [InlineData("3")]
    [InlineData("4")]
    [InlineData("5")]
    public void GetUrns_MatchesLegacyExporter(string newspaper)
    {
        var query = Tools.CreateDocument(
            Tools.Attr("Newspaper", newspaper));

        var result = _engine.Execute(query);

        var exporter = new UrnExporter(_database);
        var streamer = new UrnStreamer(_database);

        var expected = exporter.GetUrns(result).ToList();
        var actual = streamer.GetUrns(result).ToList();

        Assert.Equal(expected.Count, actual.Count);

        // Both implementations must return the same URNs.
        Assert.Equal(
            expected.OrderBy(x => x),
            actual.OrderBy(x => x));

        Assert.Equal(result.SelectionCount, actual.Count);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("2")]
    [InlineData("3")]
    [InlineData("4")]
    [InlineData("5")]
    public void GetUrns_ReturnsUniqueUrns(
        string newspaper)
    {
        var query = Tools.CreateDocument(
            Tools.Attr("Newspaper", newspaper));

        var result = _engine.Execute(query);

        var streamer = new UrnStreamer(_database);

        var urns = streamer.GetUrns(result).ToList();

        Assert.Equal(urns.Count, urns.Distinct().Count());
    }

    [Fact]
    public void GetUrns_IsRepeatable()
    {
        var query = Tools.CreateDocument(
            Tools.Attr("Newspaper", "1"));

        var result = _engine.Execute(query);

        var streamer = new UrnStreamer(_database);

        var first = streamer.GetUrns(result).ToList();
        var second = streamer.GetUrns(result).ToList();

        Assert.Equal(first, second);
    }

    [Fact]
    public async Task GetUrns_CanEnumerateParallelResults()
    {
        var tasks = Enumerable.Range(1, 100)
            .Select(i => Task.Run(() =>
            {
                var newspaper = ((i - 1) % 5 + 1).ToString();

                var query = Tools.CreateDocument(
                    Tools.Attr("Newspaper", newspaper));

                var result = _engine.Execute(query);

                var streamer = new UrnStreamer(_database);

                var count = streamer.GetUrns(result).Count();

                return (
                    Newspaper: newspaper,
                    Count: count);
            }));

        var results = await Task.WhenAll(tasks);

        foreach (var result in results)
        {
            Assert.Equal(
                _engine.GetValueTally(
                    "Newspaper",
                    result.Newspaper),
                result.Count);
        }
    }

    [Fact]
    public void GetUrns_Age20_MatchesSourceDatabase()
    {
        // Execute Age = 20 against Million7.
        var query = Tools.CreateDocument(
            Tools.Attr("Age", "20"));

        var result = _engine.Execute(query);

        Assert.Equal(12_020, result.SelectionCount);

        // Generate permanent URNs using the new streamer.
        var streamer = new UrnStreamer(_database);

        var actual = streamer.GetUrns(result)
            .OrderBy(urn => urn)
            .ToArray();

        // Load the independently generated reference URNs
        // from the original SQLite database.
        var referencePath = Path.Combine(
            "..",
            "..",
            "..",
            "Data",
            "Urns",
            "Million7_Age20.txt");

        var expected = File.ReadLines(referencePath)
            .Select(long.Parse)
            .OrderBy(urn => urn)
            .ToArray();

        // Both sources must contain the expected number of URNs.
        Assert.Equal(12_020, expected.Length);
        Assert.Equal(12_020, actual.Length);

        // Neither source should contain duplicate URNs.
        Assert.Equal(
            expected.Length,
            expected.Distinct().Count());

        Assert.Equal(
            actual.Length,
            actual.Distinct().Count());

        // Compare every permanent URN.
        Assert.Equal(expected, actual);
    }
}