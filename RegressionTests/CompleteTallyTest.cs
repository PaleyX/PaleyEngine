using System.Xml.Linq;

namespace RegressionTests;

public class CompleteTallyTest(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public void Each_Attribute_Value_Pair_Matches_Tally()
    {
        foreach (var attribute in fixture.Attributes.Root.Elements())
        {
            var attributeId = attribute.Attribute("id")?.Value;
            var description = attribute.Attribute("name")?.Value;

            Assert.NotNull(attributeId);
            Assert.NotNull(description);

            foreach (var value in fixture.Values.Root.Elements().Where(v => v.Attribute("id").Value == attributeId))
            {
                var tally = Convert.ToInt32(value.Attribute("tally")?.Value);

                var countDocument = GetCountDocument(description, value.Attribute("value").Value);
                var result = fixture.PaleyEngine.Execute(countDocument);

                Assert.Equal(tally, result.SelectionCount);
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
