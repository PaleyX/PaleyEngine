using System.Xml.Linq;
using PaleyEngine.Blazor.Models;

namespace PaleyEngine.Blazor.Query;

public sealed class QueryBuilder
{
    public string Build(
        AttributeNode attribute)
    {
        var document =
            new XDocument(
                new XElement(
                    "Count",
                    new XAttribute(
                        "lev",
                        "individuals"),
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

                    new XElement(
                        "selection",

                        new XElement(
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
                                "0"),

                            new XAttribute(
                                "l",
                                "0"),

                            attribute.SelectedValues.Select(
                                value =>
                                    new XElement(
                                        "value",
                                        value))))));

        return document.ToString();
    }
}