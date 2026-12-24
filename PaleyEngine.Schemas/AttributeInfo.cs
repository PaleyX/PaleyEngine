using System.Xml.Serialization;

namespace PaleyEngine.Schemas;

/// <summary>
/// Represents an attribute defined in attributes.lki.
/// </summary>
public sealed record AttributeInfo
{
    [XmlAttribute("id")]
    public int Id { get; set; }

    [XmlAttribute("name")]
    public string Name { get; set; } = "";

    [XmlAttribute("group")]
    public string? Group { get; set; }

    [XmlAttribute("type")]
    public string Type { get; set; } = "";

    [XmlAttribute("system")]
    public bool IsSystem { get; set; }
}