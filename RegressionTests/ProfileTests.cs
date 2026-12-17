using System.Xml.Linq;

namespace RegressionTests;

public class ProfileTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public void Profile_Selected_Value_Matches_Query_Count()
    {
        var attribute =
            fixture.Attributes.Root!
                .Elements()
                .First();

        var attributeId =
            attribute.Attribute("id")!.Value;

        var attributeName =
            attribute.Attribute("name")!.Value;

        var value =
            fixture.Values.Root!
                .Elements()
                .First(v =>
                    v.Attribute("id")?.Value == attributeId)
                .Attribute("value")!.Value;

        var document =
            GetCountDocument(
                attributeName,
                value);

        var queryResult =
            fixture.PaleyEngine.Execute(document);

        var profile =
            fixture.PaleyEngine.Profile(
                queryResult,
                attributeName);

        var item =
            profile.Items.Single(
                i => i.Value == value);

        Assert.Equal(
            queryResult.SelectionCount,
            item.Selection);

        Assert.Equal(
            item.Universe,
            item.Selection);
    }

    [Fact]
    public void Profile_Universe_Matches_Value_Tallies()
    {
        var document =
            new XDocument(
                new XElement(
                    "Count",
                    new XAttribute("lev", "individuals"),
                    new XAttribute("ver", "y"),
                    new XAttribute("date", "x"),
                    new XElement(
                        "generator",
                        "RegressionTests"),
                    new XElement(
                        "database",
                        "Million7"),
                    new XElement("selection")));

        var queryResult =
            fixture.PaleyEngine.Execute(document);

        Assert.Equal(
            queryResult.UniverseCount,
            queryResult.SelectionCount);

        foreach (var attribute in
                 fixture.Attributes.Root!.Elements())
        {
            var attributeName =
                attribute.Attribute("name")!.Value;

            var profile =
                fixture.PaleyEngine.Profile(
                    queryResult,
                    attributeName);

            foreach (var item in profile.Items)
            {
                Assert.Equal(
                    item.Universe,
                    item.Selection);
            }
        }
    }

    private static XDocument GetCountDocument(string attributeName, string value)
    {
        var document = new XDocument(
            new XElement("Count",
                new XAttribute("lev", "individuals"),
                new XAttribute("ver", "y"),
                new XAttribute("date", "x"),
                new XElement("generator", "PaleyEngineRepl"),
                new XElement("database", "Million7"),
                new XElement("selection",
                    new XElement("attr",
                        new XAttribute("id", attributeName),
                        new XAttribute("op", "="),
                        new XAttribute("lev", "gort"),
                        new XAttribute("t", "0"),
                        new XAttribute("l", "0"),
                        new XElement("value", value)
                    )
                )
            )
        );

        return document;
    }
}

