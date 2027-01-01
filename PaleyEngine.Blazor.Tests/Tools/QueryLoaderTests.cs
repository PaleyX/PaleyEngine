using System.Xml.Linq;
using PaleyEngine.Blazor.Models;
using PaleyEngine.Blazor.Tools;
using Xunit;

namespace PaleyEngine.Blazor.Tests.Tools;

public sealed class QueryLoaderTests
{
    private readonly QueryBuilder _builder = new();
    private readonly QueryLoader _loader = new();

    [Fact]
    public void Load_RestoresNestedLogic()
    {
        var original = new DesignCanvas();

        var outer = new LogicNode
        {
            Type = "OR",
            Left = 25,
            Top = 40,
            Width = 400,
            Height = 300
        };

        var inner = new LogicNode
        {
            Type = "AND",
            Left = 15,
            Top = 20,
            Width = 250,
            Height = 180
        };

        var not = new LogicNode
        {
            Type = "NOT",
            Left = 30,
            Top = 45,
            Width = 200,
            Height = 150
        };

        inner.Canvas.AddNode(not);
        outer.Canvas.AddNode(inner);
        original.AddNode(outer);

        var restored = RoundTrip(original);

        Assert.Equal(
            "OR",
            Assert.Single(restored.LogicNodes).Type);

        var restoredOuter = Assert.Single(restored.LogicNodes);
        var restoredInner = Assert.Single(restoredOuter.Canvas.LogicNodes);
        var restoredNot = Assert.Single(restoredInner.Canvas.LogicNodes);

        Assert.Equal("AND", restoredInner.Type);
        Assert.Equal("NOT", restoredNot.Type);

        Assert.Equal(25, restoredOuter.Left);
        Assert.Equal(40, restoredOuter.Top);
        Assert.Equal(400, restoredOuter.Width);
        Assert.Equal(300, restoredOuter.Height);

        Assert.Equal(15, restoredInner.Left);
        Assert.Equal(20, restoredInner.Top);

        Assert.Equal(30, restoredNot.Left);
        Assert.Equal(45, restoredNot.Top);

        Assert.NotEqual(outer.Id, restoredOuter.Id);
        Assert.NotEqual(inner.Id, restoredInner.Id);
        Assert.NotEqual(not.Id, restoredNot.Id);
    }

    [Fact]
    public void Load_RestoresAttributesAndSelectedValues()
    {
        var original = new DesignCanvas();

        var attribute = new AttributeNode
        {
            Name = "DOB Year",
            Left = 75,
            Top = 120
        };

        attribute.SelectedValues.AddRange(
        [
            "1980",
            "1985",
            "1990"
        ]);

        original.AddAttribute(attribute);

        var restored = RoundTrip(original);

        var result = Assert.Single(restored.Attributes);

        Assert.Equal("DOB Year", result.Name);
        Assert.Equal(75, result.Left);
        Assert.Equal(120, result.Top);

        Assert.Equal(
            ["1980", "1985", "1990"],
            result.SelectedValues);

        Assert.NotEqual(attribute.Id, result.Id);
    }

    [Fact]
    public void Load_PreservesLibraryReference()
    {
        var libraryId = Guid.NewGuid();

        var original = new DesignCanvas();

        var library = new LibraryNode
        {
            LibraryId = libraryId,
            Name = "Core Home Counties",
            Left = 30,
            Top = 45
        };

        original.AddLeaf(library);

        var restored = RoundTrip(original);

        var result = Assert.IsType<LibraryNode>(
            Assert.Single(restored.Leaves));

        Assert.Equal(libraryId, result.LibraryId);
        Assert.Equal("Core Home Counties", result.Name);
        Assert.Equal(30, result.Left);
        Assert.Equal(45, result.Top);

        Assert.NotEqual(library.Id, result.Id);
    }

    [Fact]
    public void Load_PreservesSnapshotReference()
    {
        var snapshotId = Guid.NewGuid();

        var original = new DesignCanvas();

        var snapshot = new SnapshotNode
        {
            SnapshotId = snapshotId,
            Name = "Divorced",
            Left = 100,
            Top = 80
        };

        original.AddLeaf(snapshot);

        var restored = RoundTrip(original);

        var result = Assert.IsType<SnapshotNode>(
            Assert.Single(restored.Leaves));

        Assert.Equal(snapshotId, result.SnapshotId);
        Assert.Equal("Divorced", result.Name);
        Assert.Equal(100, result.Left);
        Assert.Equal(80, result.Top);

        Assert.NotEqual(snapshot.Id, result.Id);
    }

    [Fact]
    public void Load_RebuildsEquivalentSelectionXml()
    {
        var original = new DesignCanvas();

        var logic = new LogicNode
        {
            Type = "AND",
            Left = 20,
            Top = 30,
            Width = 300,
            Height = 200
        };

        var attribute = new AttributeNode
        {
            Name = "Director",
            Left = 10,
            Top = 15
        };

        attribute.SelectedValues.Add("Y");

        logic.Canvas.AddAttribute(attribute);

        logic.Canvas.AddLeaf(new LibraryNode
        {
            LibraryId = Guid.NewGuid(),
            Name = "Core Home Counties",
            Left = 140,
            Top = 20
        });

        original.AddNode(logic);

        var originalXml = _builder.BuildLibrary(original);

        var restored = _loader.Load(originalXml);

        var restoredXml = _builder.BuildLibrary(restored);

        Assert.True(
            XNode.DeepEquals(
                XDocument.Parse(originalXml),
                XDocument.Parse(restoredXml)));
    }

    [Fact]
    public void Load_RejectsMissingSelection()
    {
        const string xml = """
            <Library ver="1.0">
                <generator>PaleyEngine.Blazor</generator>
            </Library>
            """;

        Assert.Throws<FormatException>(
            () => _loader.Load(xml));
    }

    [Fact]
    public void Load_RejectsUnknownNodeType()
    {
        const string xml = """
            <Library ver="1.0">
                <selection>
                    <unknown />
                </selection>
            </Library>
            """;

        Assert.Throws<FormatException>(
            () => _loader.Load(xml));
    }

    [Fact]
    public void Load_RejectsInvalidStoredGuid()
    {
        const string xml = """
            <Library ver="1.0">
                <selection>
                    <library
                        id="not-a-guid"
                        name="Test"
                        l="10"
                        t="20" />
                </selection>
            </Library>
            """;

        Assert.Throws<FormatException>(
            () => _loader.Load(xml));
    }

    [Fact]
    public void Load_RestoresSnapshotCountXml()
    {
        var original = new DesignCanvas();

        var logic = new LogicNode
        {
            Type = "AND",
            Left = 40,
            Top = 60,
            Width = 350,
            Height = 250
        };

        var attribute = new AttributeNode
        {
            Name = "Director",
            Left = 15,
            Top = 25
        };

        attribute.SelectedValues.Add("Y");

        logic.Canvas.AddAttribute(attribute);
        original.AddNode(logic);

        // Snapshots contain complete Count XML,
        // including database and filter information.
        var xml = _builder.Build(
            original,
            "PaleyEngine",
            "individuals");

        var restored = _loader.Load(xml);

        var restoredLogic =
            Assert.Single(restored.LogicNodes);

        var restoredAttribute =
            Assert.Single(restoredLogic.Canvas.Attributes);

        Assert.Equal("AND", restoredLogic.Type);
        Assert.Equal(40, restoredLogic.Left);
        Assert.Equal(60, restoredLogic.Top);
        Assert.Equal(350, restoredLogic.Width);
        Assert.Equal(250, restoredLogic.Height);

        Assert.Equal("Director", restoredAttribute.Name);
        Assert.Equal(["Y"], restoredAttribute.SelectedValues);

        Assert.NotEqual(logic.Id, restoredLogic.Id);
        Assert.NotEqual(attribute.Id, restoredAttribute.Id);

        // Rebuilding the selection must preserve
        // the complete Count XML structure.
        var rebuiltXml = _builder.Build(
            restored,
            "PaleyEngine",
            "individuals");

        var originalSelection =
            XDocument.Parse(xml).Root!.Element("selection");

        var restoredSelection =
            XDocument.Parse(rebuiltXml).Root!.Element("selection");

        Assert.True(
            XNode.DeepEquals(
                originalSelection,
                restoredSelection));
    }

    [Fact]
    public void Load_CreatesIndependentCanvas()
    {
        var original = new DesignCanvas();

        var attribute = new AttributeNode
        {
            Name = "Director",
            Left = 20,
            Top = 30
        };

        attribute.SelectedValues.Add("Y");

        original.AddAttribute(attribute);

        var restored = RoundTrip(original);

        var restoredAttribute =
            Assert.Single(restored.Attributes);

        // Modify the reconstructed node.
        restoredAttribute.Name = "Changed";
        restoredAttribute.Left = 200;
        restoredAttribute.SelectedValues.Clear();
        restoredAttribute.SelectedValues.Add("N");

        // The original must remain unchanged.
        var originalAttribute =
            Assert.Single(original.Attributes);

        Assert.Equal("Director", originalAttribute.Name);
        Assert.Equal(20, originalAttribute.Left);
        Assert.Equal(30, originalAttribute.Top);
        Assert.Equal(["Y"], originalAttribute.SelectedValues);

        Assert.NotSame(original, restored);
        Assert.NotSame(originalAttribute, restoredAttribute);
    }

    private DesignCanvas RoundTrip(DesignCanvas original)
    {
        var xml = _builder.BuildLibrary(original);

        return _loader.Load(xml);
    }
}