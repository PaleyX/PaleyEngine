using System.Xml.Linq;

namespace RegressionTests;

public class DatabaseFixture : IDisposable
{
    public DatabaseFixture()
    {
        // Resolve the test database relative to the test assembly.
        // Path.Combine uses the correct directory separators
        // for Windows and Linux.
        var databaseDirectory = Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                "..",
                "..",
                "..",
                "Data",
                "Million7"));

        Attributes = XDocument.Load(
            Path.Combine(databaseDirectory, "attributes.lki"));

        Values = XDocument.Load(
            Path.Combine(databaseDirectory, "values.lki"));

        Assert.NotNull(Attributes.Root);
        Assert.Equal(7, Attributes.Root.Elements().Count());

        Assert.NotNull(Values.Root);
        Assert.Equal(6758, Values.Root.Elements().Count());

        PaleyEngine = new PaleyEngine.PaleyEngine(
            Path.Combine(databaseDirectory, "info.lki"));
    }

    public PaleyEngine.PaleyEngine PaleyEngine { get; }

    public XDocument Attributes { get; }

    public XDocument Values { get; }

    public void Dispose()
    {
        // No resources to release currently.
    }
}