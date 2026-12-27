using System.Xml.Linq;
using PaleyEngine.Blazor.Models;
using PaleyEngine.Blazor.Tools;

namespace PaleyEngine.Blazor.Tests.Tools;

public sealed class QueryBuilderTests
{
    private readonly QueryBuilder _builder = new();

    private const string DatabaseName = "Gort";
    private const string Filter = "individuals";

    [Fact]
    public void Build_ShouldCreateCountDocument()
    {
        var canvas = new DesignCanvas();

        var xml =
            _builder.Build(canvas, DatabaseName, Filter);

        var document =
            XDocument.Parse(xml);

        Assert.Equal(
            DatabaseName,
            document.Root?.Element("database")?.Value);

        Assert.Equal(
            Filter,
            document.Root?.Attribute("lev")?.Value);

        Assert.Equal(
            "Count",
            document.Root?.Name.LocalName);

        Assert.NotNull(
            document.Root?.Element(
                "selection"));
    }

    [Fact]
    public void Build_ShouldGenerateSingleAttribute()
    {
        var canvas = new DesignCanvas();

        var attribute =
            new AttributeNode
            {
                Name = "Gender"
            };

        attribute.SelectedValues.Add("Male");

        canvas.AddAttribute(attribute);

        var xml = _builder.Build(canvas, DatabaseName, Filter);

        var document = XDocument.Parse(xml);

        var attr = document.Descendants("attr").Single();

        Assert.Equal(
            "Gender",
            attr.Attribute("id")?.Value);

        Assert.Equal(
            "Male",
            attr.Element("value")?.Value);
    }

    [Fact]
    public void Build_ShouldGenerateMultipleAttributeValues()
    {
        var canvas = new DesignCanvas();

        var attribute =
            new AttributeNode
            {
                Name = "Gender"
            };

        attribute.SelectedValues.Add("Male");
        attribute.SelectedValues.Add("Female");

        canvas.AddAttribute(attribute);

        var xml = _builder.Build(canvas, DatabaseName, Filter);

        var document = XDocument.Parse(xml);

        var values =
            document
                .Descendants("attr")
                .Single()
                .Elements("value")
                .Select(v => v.Value)
                .ToList();

        Assert.Contains(
            "Male",
            values);

        Assert.Contains(
            "Female",
            values);

        Assert.Equal(
            2,
            values.Count);
    }

    [Fact]
    public void Build_ShouldGenerateLogicNode()
    {
        var canvas = new DesignCanvas();

        var logic =
            new LogicNode
            {
                Type = "OR"
            };

        canvas.AddNode(logic);

        var xml = _builder.Build(canvas, DatabaseName, Filter);

        var document = XDocument.Parse(xml);

        var logicElement =
            document
                .Descendants("logic")
                .Single();

        Assert.Equal(
            "OR",
            logicElement
                .Attribute("type")
                ?.Value);
    }

    [Fact]
    public void Build_ShouldGenerateNestedAttributes()
    {
        var canvas = new DesignCanvas();

        var logic =
            new LogicNode
            {
                Type = "OR"
            };

        var region =
            new AttributeNode
            {
                Name = "Region"
            };

        region.SelectedValues.Add("Asia");

        var itemType =
            new AttributeNode
            {
                Name = "Item Type"
            };

        itemType.SelectedValues.Add("Meat");

        logic.Canvas.AddAttribute(region);
        logic.Canvas.AddAttribute(itemType);

        canvas.AddNode(logic);

        var xml = _builder.Build(canvas, DatabaseName, Filter);

        var document = XDocument.Parse(xml);

        var logicElement =
            document
                .Descendants("logic")
                .Single();

        var attributes =
            logicElement
                .Elements("attr")
                .ToList();

        Assert.Equal(
            2,
            attributes.Count);

        Assert.Contains(
            attributes,
            a => a.Attribute("id")?.Value == "Region");

        Assert.Contains(
            attributes,
            a => a.Attribute("id")?.Value == "Item Type");
    }

    [Fact]
    public void Build_ShouldGenerateNestedLogic()
    {
        var canvas = new DesignCanvas();

        var outer =
            new LogicNode
            {
                Type = "OR"
            };

        var inner =
            new LogicNode
            {
                Type = "NOT"
            };

        var attribute =
            new AttributeNode
            {
                Name = "Gender"
            };

        attribute.SelectedValues.Add("Male");
        inner.Canvas.AddAttribute(attribute);

        outer.Canvas.AddNode(inner);
        canvas.AddNode(outer);

        var xml = _builder.Build(canvas, DatabaseName, Filter);

        var document = XDocument.Parse(xml);

        var logicNodes =
            document
                .Descendants("logic")
                .ToList();

        Assert.Equal(
            2,
            logicNodes.Count);

        Assert.Contains(
            logicNodes,
            l => l.Attribute("type")?.Value == "OR");

        Assert.Contains(
            logicNodes,
            l => l.Attribute("type")?.Value == "NOT");

        Assert.Equal(
            "Gender",
            document
                .Descendants("attr")
                .Single()
                .Attribute("id")
                ?.Value);
    }

    [Fact]
    public void BuildSignature_ShouldIgnorePositioning()
    {
        var canvas = new DesignCanvas();

        var logic = new LogicNode
        {
            Type = "AND",
            Left = 50,
            Top = 100,
            Width = 300,
            Height = 200
        };

        canvas.AddNode(logic);

        var original = _builder.BuildSignature(canvas, Filter);

        logic.Left = 200;
        logic.Top = 300;
        logic.Width = 500;
        logic.Height = 400;
        logic.ZIndex = 10;

        var modified = _builder.BuildSignature(canvas, Filter);

        Assert.Equal(original, modified);
    }

    [Fact]
    public void BuildSignature_ShouldDetectLogicChange()
    {
        var canvas = new DesignCanvas();

        var logic = new LogicNode
        {
            Type = "AND"
        };

        canvas.AddNode(logic);

        var original = _builder.BuildSignature(canvas, Filter);

        logic.Type = "OR";

        var modified = _builder.BuildSignature(canvas, Filter);

        Assert.NotEqual(original, modified);
    }

    [Fact]
    public void BuildSignature_ShouldDetectValueChange()
    {
        var canvas = new DesignCanvas();

        var attribute = new AttributeNode
        {
            Name = "Gender"
        };

        attribute.SelectedValues.Add("Male");

        canvas.AddAttribute(attribute);

        var original = _builder.BuildSignature(canvas, Filter);

        attribute.SelectedValues.Add("Female");

        var modified = _builder.BuildSignature(canvas, Filter);

        Assert.NotEqual(original, modified);
    }

    [Fact]
    public void BuildSignature_ShouldIgnoreAttributeOrder()
    {
        var first = new DesignCanvas();
        var second = new DesignCanvas();

        first.AddAttribute(new AttributeNode
        {
            Name = "Gender"
        });

        first.AddAttribute(new AttributeNode
        {
            Name = "Region"
        });

        second.AddAttribute(new AttributeNode
        {
            Name = "Region"
        });

        second.AddAttribute(new AttributeNode
        {
            Name = "Gender"
        });

        Assert.Equal(
            _builder.BuildSignature(first, Filter),
            _builder.BuildSignature(second, Filter));
    }

    [Fact]
    public void BuildSignature_ShouldDetectParentChange()
    {
        var canvas = new DesignCanvas();

        var andNode = new LogicNode
        {
            Type = "AND"
        };

        var orNode = new LogicNode
        {
            Type = "OR"
        };

        var attribute = new AttributeNode
        {
            Name = "Gender"
        };

        attribute.SelectedValues.Add("Male");

        andNode.Canvas.AddAttribute(attribute);

        canvas.AddNode(andNode);
        canvas.AddNode(orNode);

        var original = _builder.BuildSignature(canvas, Filter);

        andNode.Canvas.ExtractAttribute(attribute.Id);

        orNode.Canvas.AddAttribute(attribute);

        var modified = _builder.BuildSignature(canvas, Filter);

        Assert.NotEqual(original, modified);
    }

    [Fact]
    public void BuildLibrary_ShouldGenerateLibraryDocument()
    {
        // Create a Designer canvas containing nested logic.
        var canvas = new DesignCanvas();

        var logic = new LogicNode
        {
            Type = "NOT",
            Left = 100,
            Top = 50,
            Width = 300,
            Height = 200
        };

        var attribute = new AttributeNode
        {
            Name = "Gender",
            Left = 40,
            Top = 60
        };

        attribute.SelectedValues.Add("Male");
        attribute.SelectedValues.Add("Female");

        logic.Canvas.AddAttribute(attribute);
        canvas.AddNode(logic);

        // Generate the Library XML.
        var xml = _builder.BuildLibrary(canvas);

        var document = XDocument.Parse(xml);

        // Verify the Library wrapper and version.
        Assert.Equal(
            "Library",
            document.Root?.Name.LocalName);

        Assert.Equal(
            "1.0",
            document.Root?.Attribute("ver")?.Value);

        Assert.Equal(
            "PaleyEngine.Blazor",
            document.Root?.Element("generator")?.Value);

        // Libraries contain selection logic but no query filter.
        Assert.NotNull(document.Root?.Element("selection"));
        Assert.Null(document.Root?.Attribute("lev"));

        // Verify nested Boolean logic.
        var logicElement =
            document.Descendants("logic").Single();

        Assert.Equal(
            "NOT",
            logicElement.Attribute("type")?.Value);

        // Verify that Designer layout information is preserved.
        Assert.Equal("100", logicElement.Attribute("l")?.Value);
        Assert.Equal("50", logicElement.Attribute("t")?.Value);
        Assert.Equal("300", logicElement.Attribute("w")?.Value);
        Assert.Equal("200", logicElement.Attribute("h")?.Value);

        // Verify the nested attribute and its selected values.
        var attr = logicElement.Element("attr");

        Assert.NotNull(attr);

        Assert.Equal(
            "Gender",
            attr.Attribute("id")?.Value);

        Assert.Equal("40", attr.Attribute("l")?.Value);
        Assert.Equal("60", attr.Attribute("t")?.Value);

        Assert.Equal(
            new[] { "Male", "Female" },
            attr.Elements("value").Select(v => v.Value));

        // The Library XML should not contain a Count element.
        Assert.Empty(document.Descendants("Count"));
    }

}