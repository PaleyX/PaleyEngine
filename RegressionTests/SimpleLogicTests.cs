using System.Xml.Linq;

namespace RegressionTests;

public class SimpleLogicTests(DatabaseFixture fixture)
    : IClassFixture<DatabaseFixture>
{
    public sealed record AttributeSelection(
        string AttributeName,
        params string[] Values);

    [Theory]
    [MemberData(nameof(SimpleOrData))]
    public void SimpleOr_ReturnsExpectedCount(string attributeName, int expectedCount, string[] values)
    {
        var document = GetSimpleOr(attributeName, values);
        var count = fixture.PaleyEngine.Count(document);

        Assert.Equal(expectedCount, count);
    }

    [Theory]
    [MemberData(nameof(SimpleAndData))]
    public void SimpleAnd_ReturnsExpectedCount(int expectedCount, AttributeSelection[] selections)
    {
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

        return CreateDocument(
            CreateAttributeElement(attributeName, values));
    }

    private static XDocument GetSimpleAnd(params AttributeSelection[] selections)
    {
        Assert.NotEmpty(selections);

        return CreateDocument(
        [
            .. selections
                .Select(s => CreateAttributeElement(
                    s.AttributeName,
                    s.Values))
        ]);
    }

    private static XDocument CreateDocument(params XElement[] selections) =>
        new(
            new XElement("Count",
                new XAttribute("lev", "x"),
                new XAttribute("ver", "y"),
                new XAttribute("date", "x"),
                new XElement("generator", "PaleyEngineRepl"),
                new XElement("database", "Million7"),
                new XElement("selection", [.. selections])));

    private static XElement CreateAttributeElement(string attributeName, IEnumerable<string> values) =>
        new(
            "attr",
            new XAttribute("id", attributeName),
            new XAttribute("op", "="),
            new XAttribute("lev", "gort"),
            new XAttribute("t", "0"),
            new XAttribute("l", "0"),
            values.Select(v => new XElement("value", v)));
}