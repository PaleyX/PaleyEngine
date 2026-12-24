using System.Xml.Serialization;

namespace PaleyEngine.Schemas;

/// <summary>
/// Represents the root of a values.lki XML document.
/// </summary>
[XmlRoot("Values")]
public sealed class ValuesDocument
{
    [XmlElement("Value")]
    public List<ValueInfo> Values { get; set; } = [];
}