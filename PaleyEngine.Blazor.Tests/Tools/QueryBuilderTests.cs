using System.Xml.Linq;
using PaleyEngine.Blazor.Models;
using PaleyEngine.Blazor.Tools;

namespace PaleyEngine.Blazor.Tests.Tools;

public sealed class QueryBuilderTests
{
    private readonly QueryBuilder _builder = new();

    [Fact]
    public void Build_ShouldCreateCountDocument()
    {
        var canvas = new DesignCanvas();

        var xml =
            _builder.Build(canvas);

        var document =
            XDocument.Parse(xml);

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

        var xml = _builder.Build(canvas);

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

        var xml = _builder.Build(canvas);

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

        var xml = _builder.Build(canvas);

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

        var xml = _builder.Build(canvas);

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

        var xml = _builder.Build(canvas);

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
}