namespace RegressionTests;

public sealed class UrnExporterTests(DatabaseFixture fixture)
    : IClassFixture<DatabaseFixture>
{
    private readonly PaleyEngine.PaleyEngine _engine =
        fixture.PaleyEngine;

    [Theory]
    [InlineData("1")]
    [InlineData("2")]
    [InlineData("3")]
    [InlineData("4")]
    [InlineData("5")]
    public void GetUrns_ReturnsExpectedNumberOfUrns(
        string newspaper)
    {
        var query = Tools.CreateDocument(
            Tools.Attr("Newspaper", newspaper));

        var result = _engine.Execute(query);

        var urns = _engine.GetUrns(result).ToList();

        Assert.Equal(result.SelectionCount, urns.Count);

        Assert.Equal(
            _engine.GetValueTally(
                "Newspaper",
                newspaper),
            urns.Count);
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

        var urns = _engine.GetUrns(result).ToList();

        Assert.Equal(urns.Count, urns.Distinct().Count());
    }

    [Fact]
    public void GetUrns_CanEnumerateMultipleResults()
    {
        var result1 = _engine.Execute(
            Tools.CreateDocument(
                Tools.Attr("Newspaper", "1")));

        var result2 = _engine.Execute(
            Tools.CreateDocument(
                Tools.Attr("Newspaper", "2")));

        var result3 = _engine.Execute(
            Tools.CreateDocument(
                Tools.Attr("Newspaper", "3")));

        var urns1 = _engine.GetUrns(result1).ToList();
        var urns2 = _engine.GetUrns(result2).ToList();
        var urns3 = _engine.GetUrns(result3).ToList();

        Assert.Equal(result1.SelectionCount, urns1.Count);
        Assert.Equal(result2.SelectionCount, urns2.Count);
        Assert.Equal(result3.SelectionCount, urns3.Count);
    }

    [Fact]
    public void GetUrns_IsRepeatable()
    {
        var query = Tools.CreateDocument(
            Tools.Attr("Newspaper", "1"));

        var result = _engine.Execute(query);

        var first = _engine.GetUrns(result).ToList();
        var second = _engine.GetUrns(result).ToList();

        Assert.Equal(first.Count, second.Count);
        Assert.Equal(first, second);
    }

    [Fact]
    public async Task GetUrns_CanEnumerateParallelResults()
    {
        var tasks = Enumerable.Range(1, 100)
            .Select(i =>
            {
                var newspaper = ((i - 1) % 5 + 1).ToString();

                return Task.Run(() =>
                {
                    var query =
                        Tools.CreateDocument(
                            Tools.Attr(
                                "Newspaper",
                                newspaper));

                    var result = _engine.Execute(query);

                    var count = _engine.GetUrns(result).Count();

                    return (Newspaper: newspaper, Count: count);
                });
            });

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
}
