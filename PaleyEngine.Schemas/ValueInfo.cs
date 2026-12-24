using System.Xml.Serialization;

namespace PaleyEngine.Schemas;

/// <summary>
/// Represents a value defined in values.lki.
/// </summary>
public sealed record ValueInfo
{
    [XmlAttribute("id")]
    public int AttributeId { get; set; }

    [XmlAttribute("value")]
    public string Value { get; set; } = "";

    [XmlAttribute("description")]
    public string Description { get; set; } = "";

    [XmlAttribute("tally")]
    public long Tally { get; set; }

    [XmlAttribute("start")]
    public long Start { get; set; }

    [XmlAttribute("number")]
    public long Number { get; set; }

    [XmlAttribute("offset")]
    public long Offset { get; set; }
}