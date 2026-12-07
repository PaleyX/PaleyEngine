using System.Xml.Linq;

namespace RegressionTests;

public class CompleteTallyTest
{
    [Fact]
    public void Each_Attribute_Value_Pair_Matches_Tally()
    {
        var attributes = XDocument.Load(@"..\..\..\Data\Million7\attributes.lki");
        var values = XDocument.Load(@"..\..\..\Data\Million7\values.lki");

        Assert.NotNull(attributes);
        Assert.NotNull(attributes.Root);
        Assert.Equal(7, attributes.Root.Elements().Count());

        Assert.NotNull(values);
        Assert.NotNull(values.Root);
        Assert.Equal(6758, values.Root.Elements().Count());

        var paleyEngine = new PaleyEngine.PaleyEngine();
        paleyEngine.OpenDatabase(@"..\..\..\Data\Million7\info.lki");

        foreach (var attribute in attributes.Root.Elements())
        {
            var attributeId = attribute.Attribute("id")?.Value;
            var description = attribute.Attribute("name")?.Value;

            Assert.NotNull(attributeId);
            Assert.NotNull(description);

            foreach (var value in values.Root.Elements().Where(v => v.Attribute("id").Value == attributeId))
            {
                var tally = Convert.ToInt32(value.Attribute("tally")?.Value);

                var countDocument = GetCountDocument(description, value.Attribute("value").Value);
                var count = paleyEngine.Count(countDocument);

                Assert.Equal(tally, count);
            }
        }
    }

    private static XDocument GetCountDocument(string attributeName, string value)
    {
        var document = new XDocument(
            new XElement("Count", 
                new XAttribute("lev", "x"), 
                new XAttribute("ver", "y"), 
                new XAttribute("date", "x"),
                    new XElement("generator", "PaleyEngineRepl"),
                    new XElement("database", "Customer"),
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
