using System.Xml.Linq;
using Xunit.Sdk;

namespace Tests;

public class IntegrationTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public void SimpleAttributesQueryWorks()
    {
        if (!fixture.DatabaseExists)
        {
            throw SkipException.ForSkip("Required file missing.");
        }

        var xml = """
                  <?xml version="1.0" encoding="utf-8" ?>
                  <Count lev="x" ver="y" date="x">
                  	<generator>PaleyEngineRepl</generator>
                  	<database>gort</database>
                  	<selection>
                  		<attr id="Region" op="=" lev="gort" t="0" l="0">
                  			<value>Asia</value> <!-- 1469 -->
                  			<value>North America</value> <!-- 215 -->
                  		</attr>
                  	</selection>
                  </Count>
                  """;

        Assert.Equal(1469 + 215, GetCount(xml));
    }

    [Fact]
    public void SimpleLogicQueryWorks()
    {
        if (!fixture.DatabaseExists)
        {
            throw SkipException.ForSkip("Required file missing.");
        }

        var xml = """
                  <?xml version="1.0" encoding="utf-8" ?>
                  <Count lev="x" ver="y" date="x">
                    <generator>PaleyEngineRepl</generator>
                    <database>gort</database>
                    <selection>
                      <logic type="OR" t="0" l="0" w="100" h="100" color="Green">
                        <attr id="Region" op="=" lev="gort" t="0" l="0">
                          <value>Europe</value>
                        </attr>
                        <logic type="NOT" t="0" l="0" w="100" h="100" color="Green">
                          <attr id="Item Type" op="=" lev="gort" t="0" l="0">
                            <value>Meat</value>
                          </attr>
                        </logic>
                      </logic>
                    </selection>
                  </Count>
                  """;

        Assert.Equal(9425, GetCount(xml));
    }

    private static long GetCount(string xml)
    {
        var paleyEngine = new PaleyEngine.PaleyEngine();
        paleyEngine.OpenDatabase(DatabaseFixture.Path);

        var document = XDocument.Parse(xml);

        return paleyEngine.Count(document);
    }
}
