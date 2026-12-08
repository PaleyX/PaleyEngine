using System.Xml.Linq;
using PaleyEngine;

namespace RegressionTests;

internal static class Tools
{
    internal static XDocument CreateDocument(string level, params XElement[] selections) =>
        new(
            new XElement("Count",
                new XAttribute("lev", level),
                new XAttribute("ver", "y"),
                new XAttribute("date", "x"),
                new XElement("generator", "PaleyEngineRepl"),
                new XElement("database", "Million7"),
                new XElement("selection", [.. selections])));

    internal static XDocument CreateDocument(params XElement[] selections) =>
        new(
            new XElement("Count",
                new XAttribute("lev", "individuals"),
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
            new XAttribute("lev", ""),
            new XAttribute("t", "0"),
            new XAttribute("l", "0"),
            values.Select(v => new XElement("value", v)));

    internal static XElement CreateLogicElement(LogicType logicType, params XElement[] children) =>
        new(
            "logic",
            new XAttribute("type", logicType.ToString().ToUpperInvariant()),
            new XAttribute("t", "0"),
            new XAttribute("l", "0"),
            new XAttribute("w", "100"),
            new XAttribute("h", "100"),
            new XAttribute("color", "Green"),
            children);

    internal static XElement And(params XElement[] children) =>
        CreateLogicElement(LogicType.And, children);

    internal static XElement Or(params XElement[] children) =>
        CreateLogicElement(LogicType.Or, children);

    internal static XElement Not(params XElement[] children) =>
        CreateLogicElement(LogicType.Not, children);

    internal static XElement Attr(string attributeName, params string[] values) =>
        CreateAttributeElement(attributeName, values);
}
