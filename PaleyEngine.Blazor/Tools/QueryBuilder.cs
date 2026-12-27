using System.Xml.Linq;
using PaleyEngine.Blazor.Models;

namespace PaleyEngine.Blazor.Tools;

public sealed class QueryBuilder
{
    /// <summary>
    /// Builds a Count XML definition for the supplied Designer canvas.
    /// The database name is supplied by the caller rather than hardcoded.
    /// </summary>
    public string Build(
        DesignCanvas canvas,
        string databaseName,
        string filter)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);

        var document =
            new XDocument(
                new XElement(
                    "Count",

                    new XAttribute(
                        "lev",
                        filter),

                    new XAttribute(
                        "ver",
                        "1"),

                    new XAttribute(
                        "date",
                        DateTime.Now.ToString("s")),

                    new XElement(
                        "generator",
                        "PaleyEngine.Blazor"),

                    new XElement(
                        "database",
                        databaseName),

                    BuildSelection(canvas)));

        return document.ToString();
    }

    /// <summary>
    /// Builds the XML definition for a reusable Library.
    /// Contains selection logic and Designer layout information,
    /// but excludes query filters and Library metadata.
    /// </summary>
    public string BuildLibrary(DesignCanvas canvas)
    {
        ArgumentNullException.ThrowIfNull(canvas);

        var document = new XDocument(
            new XElement(
                "Library",
                new XAttribute("ver", "1.0"),
                new XElement(
                    "generator",
                    "PaleyEngine.Blazor"),
                BuildSelection(canvas)));

        return document.ToString();
    }

    public string BuildSignature(
        DesignCanvas canvas,
        string filter)
    {
        var signature =
            new XElement(
                "Count",

                new XAttribute(
                    "lev",
                    filter),

                BuildSignatureSelection(canvas));

        return signature.ToString(
            SaveOptions.DisableFormatting);
    }

    private XElement BuildSignatureSelection(DesignCanvas canvas)
    {
        var nodes =
            canvas.DesignerNodes
                .Select(BuildSignatureNode)
                .OrderBy(
                    node => node.ToString(
                        SaveOptions.DisableFormatting),
                    StringComparer.Ordinal);

        return new XElement(
            "selection",
            nodes);
    }

    /// <summary>
    /// Builds a signature node using exhaustive matching
    /// over the supported Designer node types.
    /// </summary>
    private XElement BuildSignatureNode(DesignerNode node)
    {
        return node switch
        {
            LogicNode logic =>
                new XElement(
                    "logic",
                    new XAttribute(
                        "type",
                        logic.Type),
                    BuildSignatureSelection(
                        logic.Canvas)),

            DesignerLeaf leaf =>
                BuildSignatureLeaf(leaf)
        };
    }

    /// <summary>
    /// Builds a signature for an Attribute or Library reference.
    /// </summary>
    private XElement BuildSignatureLeaf(DesignerLeaf leaf)
    {
        return leaf switch
        {
            AttributeNode attribute =>
                new XElement(
                    "attr",
                    new XAttribute(
                        "id",
                        attribute.Name),
                    attribute.SelectedValues.Select(
                        value =>
                            new XElement(
                                "value",
                                value))),

            LibraryNode library =>
                new XElement(
                    "library",
                    new XAttribute(
                        "id",
                        library.LibraryId)),

            SnapshotNode snapshot =>
                new XElement(
                    "snapshot",
                    new XAttribute(
                        "id",
                        snapshot.SnapshotId))
        };
    }

    private XElement BuildSelection(DesignCanvas canvas)
    {
        return new XElement(
            "selection",
            canvas.DesignerNodes.Select(
                BuildNode));
    }

    /// <summary>
    /// Builds XML for any supported Designer node.
    /// </summary>
    private XElement BuildNode(DesignerNode node)
    {
        return node switch
        {
            LogicNode logic =>
                BuildLogic(logic),

            DesignerLeaf leaf =>
                BuildLeaf(leaf)
        };
    }

    /// <summary>
    /// Builds XML for a supported Designer leaf.
    /// </summary>
    private XElement BuildLeaf(DesignerLeaf leaf)
    {
        return leaf switch
        {
            AttributeNode attribute =>
                BuildAttribute(attribute),

            LibraryNode library =>
                BuildLibraryReference(library),

            SnapshotNode snapshot =>
                BuildSnapshotReference(snapshot)
        };
    }

    private XElement BuildLogic(LogicNode node)
    {
        return new XElement(
            "logic",

            new XAttribute(
                "type",
                node.Type),

            new XAttribute(
                "l",
                node.Left),

            new XAttribute(
                "t",
                node.Top),

            new XAttribute(
                "w",
                node.Width),

            new XAttribute(
                "h",
                node.Height),

            new XAttribute(
                "color",
                "Green"),

            node.Canvas.DesignerNodes.Select(
                BuildNode));
    }

    private XElement BuildAttribute(AttributeNode attribute)
    {
        return new XElement(
            "attr",

            new XAttribute(
                "id",
                attribute.Name),

            new XAttribute(
                "op",
                "="),

            new XAttribute(
                "lev",
                ""),

            new XAttribute(
                "t",
                attribute.Top),

            new XAttribute(
                "l",
                attribute.Left),

            new XAttribute(
                "color",
                "Blue"),

            attribute.SelectedValues.Select(
                value =>
                    new XElement(
                        "value",
                        value)));
    }

    /// <summary>
    /// Serialises a reference to a saved Library.
    ///
    /// The GUID identifies the Library; its name is included
    /// for readability and debugging only.
    /// </summary>
    private XElement BuildLibraryReference(LibraryNode library)
    {
        return new XElement(
            "library",
            new XAttribute("id", library.LibraryId),
            new XAttribute("name", library.Name),
            new XAttribute("l", library.Left),
            new XAttribute("t", library.Top));
    }

    /// <summary>
    /// Serialises a reference to a saved Snapshot.
    ///
    /// The GUID identifies the Snapshot; its name is included
    /// for readability and debugging only.
    /// </summary>
    private XElement BuildSnapshotReference(SnapshotNode snapshot)
    {
        return new XElement(
            "snapshot",
            new XAttribute("id", snapshot.SnapshotId),
            new XAttribute("name", snapshot.Name),
            new XAttribute("l", snapshot.Left),
            new XAttribute("t", snapshot.Top));
    }
}