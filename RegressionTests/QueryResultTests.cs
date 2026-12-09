namespace RegressionTests;

//
// QueryResult tests.
//
// Historically the engine retained only the most recent query bitmap.
// These tests verify that query execution is now stateless and that
// multiple results can coexist independently.
//
public sealed class QueryResultTests(DatabaseFixture fixture)
    : IClassFixture<DatabaseFixture>
{
    private readonly PaleyEngine.PaleyEngine _engine =
        fixture.PaleyEngine;

    [Fact]
    public void Execute_ReturnsIndependentResults()
    {
        var firstQuery = Tools.CreateDocument(
            Tools.Attr("Gender", "Male"));

        var secondQuery = Tools.CreateDocument(
            Tools.Attr("Gender", "Female"));

        var firstResult = _engine.Execute(firstQuery);
        var firstCount = firstResult.SelectionCount;

        var secondResult = _engine.Execute(secondQuery);
        var secondCount = secondResult.SelectionCount;

        Assert.Equal(firstCount, firstResult.SelectionCount);
        Assert.Equal(secondCount, secondResult.SelectionCount);

        Assert.Equal(_engine.GetValueTally("Gender", "Male"), firstCount);
        Assert.Equal(_engine.GetValueTally("Gender", "Female"), secondCount);
    }

    [Fact]
    public void Execute_DoesNotModifyExistingResults()
    {
        var query = Tools.CreateDocument(
            Tools.Attr("Newspaper", "1"));

        var firstResult = _engine.Execute(query);

        var expectedCount = firstResult.SelectionCount;

        for (var i = 0; i < 10; i++)
        {
            _engine.Execute(query);
        }

        Assert.Equal(expectedCount, firstResult.SelectionCount);
        Assert.Equal(_engine.GetValueTally("Newspaper", "1"), expectedCount);
    }

    [Fact]
    public void Execute_CanMaintainMultipleActiveResults()
    {
        var queryA = Tools.CreateDocument(
            Tools.Attr("Newspaper", "1"));

        var queryB = Tools.CreateDocument(
            Tools.Attr("Newspaper", "2"));

        var queryC = Tools.CreateDocument(
            Tools.Attr("Newspaper", "3"));

        var resultA = _engine.Execute(queryA);
        var resultB = _engine.Execute(queryB);
        var resultC = _engine.Execute(queryC);

        Assert.Equal(_engine.GetValueTally("Newspaper", "1"), resultA.SelectionCount);
        Assert.Equal(_engine.GetValueTally("Newspaper", "2"), resultB.SelectionCount);
        Assert.Equal(_engine.GetValueTally("Newspaper", "3"), resultC.SelectionCount);

        // Re-read the first result after multiple
        // subsequent query executions.
        Assert.Equal(_engine.GetValueTally("Newspaper", "1"), resultA.SelectionCount);
    }

    [Fact]
    public async Task Execute_CanMaintainParallelResults()
    {
        var query1 = Tools.CreateDocument(
            Tools.Attr("Newspaper", "1"));

        var query2 = Tools.CreateDocument(
            Tools.Attr("Newspaper", "2"));

        var query3 = Tools.CreateDocument(
            Tools.Attr("Newspaper", "3"));

        var query4 = Tools.CreateDocument(
            Tools.Attr("Newspaper", "4"));

        var query5 = Tools.CreateDocument(
            Tools.Attr("Newspaper", "5"));

        var results = await Task.WhenAll(
        [
            Task.Run(() => _engine.Execute(query1)),
            Task.Run(() => _engine.Execute(query2)),
            Task.Run(() => _engine.Execute(query3)),
            Task.Run(() => _engine.Execute(query4)),
            Task.Run(() => _engine.Execute(query5))
        ]);

        Assert.Equal(
            _engine.GetValueTally("Newspaper", "1"),
            results[0].SelectionCount);

        Assert.Equal(
            _engine.GetValueTally("Newspaper", "2"),
            results[1].SelectionCount);

        Assert.Equal(
            _engine.GetValueTally("Newspaper", "3"),
            results[2].SelectionCount);

        Assert.Equal(
            _engine.GetValueTally("Newspaper", "4"),
            results[3].SelectionCount);

        Assert.Equal(
            _engine.GetValueTally("Newspaper", "5"),
            results[4].SelectionCount);
    }

    [Fact]
    public async Task Execute_CanRunQueriesInParallel()
    {
        var tasks = Enumerable.Range(0, 100)
            .Select(i =>
            {
                var newspaper = ((i % 5) + 1).ToString();

                return Task.Run(() =>
                {
                    var query = Tools.CreateDocument(
                        Tools.Attr("Newspaper", newspaper));

                    var result = _engine.Execute(query);

                    return (
                        Newspaper: newspaper,
                        Count: result.SelectionCount);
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
