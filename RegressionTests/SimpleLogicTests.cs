using System.Xml.Linq;

namespace RegressionTests;

/// <summary>
/// Simple logic within and between attributes - no "Logic" elements
/// </summary>
public class SimpleLogicTests(DatabaseFixture fixture)
    : IClassFixture<DatabaseFixture>
{
    private const int Universe = 1_000_007;

    [Fact]
    public void Universe_ReturnsExpectedCount()
    {
        var document = Tools.CreateDocument();

        var count = fixture.PaleyEngine.Count(document);

        Assert.Equal(Universe, count);
    }

    [Theory]
    [MemberData(nameof(SimpleOrData))]
    public void SimpleOr_ReturnsExpectedCount(string attributeName, int expectedCount, string[] values)
    {
        // one attribute - values are ORed together
        var document = GetSimpleOr(attributeName, values);
        var count = fixture.PaleyEngine.Count(document);

        Assert.Equal(expectedCount, count);
    }

    [Theory]
    [MemberData(nameof(SimpleAndData))]
    public void SimpleAnd_ReturnsExpectedCount(int expectedCount, AttributeSelection[] selections)
    {
        // multiple attributes - ANDed together
        var document = GetSimpleAnd(selections);
        var count = fixture.PaleyEngine.Count(document);

        Assert.Equal(expectedCount, count);
    }

    public static TheoryData<string, int, string[]> SimpleOrData =>
        new()
        {
            { "Newspaper", 127577, ["2", "5"] },
            { "Town", 426219, ["London", "Leeds"] },
            { "Age", 39841, ["20", "30", "40"] }
        };

    public static TheoryData<int, AttributeSelection[]> SimpleAndData =>
        new()
        {
            {
                5168,
                [
                    new("Newspaper", "2", "4"),
                    new("Town", "Manchester", "Bradford")
                ]
            },
            {   
                255,
                [
                    new("Age", "20", "21", "30"),
                    new("Postcode area", "HX", "SA")
               ]
            }
        };

    private static XDocument GetSimpleOr(string attributeName, params string[] values)
    {
        Assert.NotEmpty(values);

        return Tools.CreateDocument(
            Tools.CreateAttributeElement(attributeName, values));
    }

    private static XDocument GetSimpleAnd(params AttributeSelection[] selections)
    {
        Assert.NotEmpty(selections);

        return Tools.CreateDocument(
        [
            .. selections
                .Select(s => Tools.CreateAttributeElement(
                    s.AttributeName,
                    s.Values))
        ]);
    }
}