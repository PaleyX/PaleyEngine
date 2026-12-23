using System.Xml.Linq;
using PaleyEngine.Blazor.Models;

namespace PaleyEngine.Blazor.Tools;

public sealed class QueryBuilder
{
    public string Build(DesignCanvas canvas, string filter = "individuals")
    {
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
                        "Million7"),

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

    public string BuildSignature(DesignCanvas canvas, string filter = "individuals")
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
            canvas.Nodes
                .Select(BuildSignatureNode)
                .OrderBy(
                    node => node.ToString(
                        SaveOptions.DisableFormatting),
                    StringComparer.Ordinal);

        return new XElement(
            "selection",
            nodes);
    }

    private XElement BuildSignatureNode(ILogicNode node)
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

            _ =>
                throw new NotSupportedException(
                    node.GetType().Name)
        };
    }

    private XElement BuildSelection(DesignCanvas canvas)
    {
        return new XElement(
            "selection",
            canvas.Nodes.Select(
                BuildNode));
    }

    private XElement BuildNode(ILogicNode node)
    {
        return node switch
        {
            AttributeNode attribute =>
                BuildAttribute(attribute),

            LogicNode logic =>
                BuildLogic(logic),

            LibraryNode library =>
                BuildLibraryReference(library),

            _ =>
                throw new NotSupportedException(
                    node.GetType().Name)
        };
    }

    private XElement BuildLogic(
        LogicNode node)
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

            node.Canvas.Nodes.Select(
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
    /// The Library's logic is resolved by the engine,
    /// rather than embedded in the query.
    /// </summary>
    private XElement BuildLibraryReference(LibraryNode library)
    {
        return new XElement(
            "library",
            new XAttribute("id", library.LibraryId),
            new XAttribute("l", library.Left),
            new XAttribute("t", library.Top));
    }
}