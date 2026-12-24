using System.Xml.Serialization;

namespace PaleyEngine.Schemas;

/// <summary>
/// Represents the root of an attributes.lki XML document.
/// </summary>
[XmlRoot("Attributes")]
public sealed class AttributesDocument
{
    [XmlElement("Attribute")]
    public List<AttributeInfo> Attributes { get; set; } = [];
}