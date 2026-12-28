using PaleyEngine;
using PaleyEngine.StorageManager;
using System.Xml.Linq;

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

    private static XElement CreateLogicElement(LogicType logicType, params XElement[] children) =>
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

    /// <summary>
    /// Creates a reference to a saved Snapshot.
    ///
    /// The GUID identifies the saved selection. The name and
    /// positioning attributes match the Count XML schema.
    /// </summary>
    internal static XElement Snapshot(Guid id, string name) =>
        new(
            "snapshot",
            new XAttribute("id", id),
            new XAttribute("name", name),
            new XAttribute("l", "0"),
            new XAttribute("t", "0"));

    /// <summary>
    /// Executes a selection against the supplied engine and saves
    /// the resulting selection as a Snapshot.
    ///
    /// Intended for regression tests using isolated database storage.
    /// </summary>
    internal static Guid SaveSnapshot(
        PaleyEngine.PaleyEngine engine,
        string name,
        XElement selection)
    {
        var query = CreateDocument(selection);

        var result = engine.Execute(query);

        var user = new StorageUser(
            Environment.UserName,
            Environment.UserName);

        return engine.SaveSnapshot(
            name,
            query.ToString(),
            null,
            result,
            user);
    }
}
