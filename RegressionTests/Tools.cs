using System.Xml.Linq;

namespace RegressionTests;

internal static class Tools
{
    internal static XDocument CreateDocument(params XElement[] selections) =>
        new(
            new XElement("Count",
                new XAttribute("lev", "x"),
                new XAttribute("ver", "y"),
                new XAttribute("date", "x"),
                new XElement("generator", "PaleyEngineRepl"),
                new XElement("database", "Million7"),
                new XElement("selection", [.. selections])));

    internal static XElement CreateAttributeElement(string attributeName, IEnumerable<string> values) =>
        new(
            "attr",
            new XAttribute("id", attributeName),
            new XAttribute("op", "="),
            new XAttribute("lev", "gort"),
            new XAttribute("t", "0"),
            new XAttribute("l", "0"),
            values.Select(v => new XElement("value", v)));
}
