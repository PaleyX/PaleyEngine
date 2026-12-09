using System.Xml.Linq;

namespace RegressionTests;

public class DatabaseFixture : IDisposable
{
    public DatabaseFixture()
    {
        Attributes = XDocument.Load(@"..\..\..\Data\Million7\attributes.lki");
        Values = XDocument.Load(@"..\..\..\Data\Million7\values.lki");

        Assert.NotNull(Attributes);
        Assert.NotNull(Attributes.Root);
        Assert.Equal(7, Attributes.Root.Elements().Count());

        Assert.NotNull(Values);
        Assert.NotNull(Values.Root);
        Assert.Equal(6758, Values.Root.Elements().Count());
        
        PaleyEngine = new PaleyEngine.PaleyEngine(@"..\..\..\Data\Million7\info.lki");
        //PaleyEngine.OpenDatabase(@"..\..\..\Data\Million7\info.lki");
    }

    public PaleyEngine.PaleyEngine PaleyEngine { get; }

    public XDocument Attributes { get; }

    public XDocument Values { get; }

    public void Dispose()
    {
        // nowt for now
    }
}