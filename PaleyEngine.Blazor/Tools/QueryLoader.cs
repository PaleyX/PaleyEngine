using System.Globalization;
using System.Xml.Linq;
using PaleyEngine.Blazor.Models;

namespace PaleyEngine.Blazor.Tools;

/// <summary>
/// Reconstructs a Designer canvas from saved selection XML.
///
/// Supports Libraries and Snapshots using the XML format
/// produced by QueryBuilder.
///
/// Loading creates new Designer node identities while
/// preserving references to stored Libraries and Snapshots.
///
/// The existing Designer canvas is never modified.
/// </summary>
public sealed class QueryLoader
{
    public DesignCanvas Load(string xml)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(xml);

        var document = XDocument.Parse(xml);

        var root = document.Root
            ?? throw new FormatException(
                "The XML document has no root element.");

        if (root.Name.LocalName is not ("Library" or "Count"))
        {
            throw new FormatException(
                $"Unsupported document type: {root.Name}.");
        }

        var selection = root.Element("selection")
            ?? throw new FormatException(
                "The document contains no selection.");

        return LoadCanvas(selection);
    }

    /// <summary>
    /// Reconstructs the contents of a canvas.
    ///
    /// Each nested logic element owns its own DesignCanvas.
    /// </summary>
    private static DesignCanvas LoadCanvas(XElement parent)
    {
        var canvas = new DesignCanvas();

        foreach (var element in parent.Elements())
        {
            switch (element.Name.LocalName)
            {
                case "logic":
                    canvas.AddNode(LoadLogic(element));
                    break;

                case "attr":
                    canvas.AddAttribute(LoadAttribute(element));
                    break;

                case "library":
                    canvas.AddLeaf(LoadLibrary(element));
                    break;

                case "snapshot":
                    canvas.AddLeaf(LoadSnapshot(element));
                    break;

                default:
                    throw new FormatException(
                        $"Unsupported selection element: {element.Name}.");
            }
        }

        return canvas;
    }

    /// <summary>
    /// Reconstructs a logic node and its nested selection.
    /// </summary>
    private static LogicNode LoadLogic(XElement element)
    {
        var type = RequiredAttribute(element, "type");

        if (type is not ("AND" or "OR" or "NOT"))
        {
            throw new FormatException(
                $"Unsupported logic type: {type}.");
        }

        var node = new LogicNode
        {
            Type = type,
            Left = ReadInt(element, "l"),
            Top = ReadInt(element, "t"),
            Width = ReadInt(element, "w"),
            Height = ReadInt(element, "h")
        };

        // QueryBuilder writes nested nodes directly beneath
        // the logic element, without a selection wrapper.
        var children = LoadCanvas(element);

        foreach (var child in children.LogicNodes.ToList())
        {
            children.ExtractNode(child.Id);
            node.Canvas.AddNode(child);
        }

        foreach (var leaf in children.Leaves.ToList())
        {
            children.RemoveLeaf(leaf.Id);
            node.Canvas.AddLeaf(leaf);
        }

        return node;
    }

    /// <summary>
    /// Reconstructs an Attribute and its selected values.
    /// </summary>
    private static AttributeNode LoadAttribute(XElement element)
    {
        var node = new AttributeNode
        {
            Name = RequiredAttribute(element, "id"),
            Left = ReadInt(element, "l"),
            Top = ReadInt(element, "t")
        };

        foreach (var value in element.Elements("value"))
        {
            node.SelectedValues.Add(value.Value);
        }

        return node;
    }

    /// <summary>
    /// Reconstructs a reference to a stored Library.
    /// </summary>
    private static LibraryNode LoadLibrary(XElement element)
    {
        return new LibraryNode
        {
            LibraryId = ReadGuid(element, "id"),
            Name = RequiredAttribute(element, "name"),
            Left = ReadInt(element, "l"),
            Top = ReadInt(element, "t")
        };
    }

    /// <summary>
    /// Reconstructs a reference to a stored Snapshot.
    /// </summary>
    private static SnapshotNode LoadSnapshot(XElement element)
    {
        return new SnapshotNode
        {
            SnapshotId = ReadGuid(element, "id"),
            Name = RequiredAttribute(element, "name"),
            Left = ReadInt(element, "l"),
            Top = ReadInt(element, "t")
        };
    }

    /// <summary>
    /// Reads a required XML attribute.
    /// </summary>
    private static string RequiredAttribute(
        XElement element,
        string name)
    {
        return (string?)element.Attribute(name)
            ?? throw new FormatException(
                $"Element '{element.Name}' is missing attribute '{name}'.");
    }

    private static int ReadInt(
        XElement element,
        string name)
    {
        var value = RequiredAttribute(element, name);

        if (!int.TryParse(
                value,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var result))
        {
            throw new FormatException(
                $"Invalid integer '{value}' for attribute '{name}'.");
        }

        return result;
    }

    private static Guid ReadGuid(
        XElement element,
        string name)
    {
        var value = RequiredAttribute(element, name);

        if (!Guid.TryParse(value, out var result))
        {
            throw new FormatException(
                $"Invalid GUID '{value}' for attribute '{name}'.");
        }

        return result;
    }
}