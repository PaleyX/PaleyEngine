using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;

namespace PaleyEngine.Schemas;

/// <summary>
/// Loads, validates and deserialises an Attributes XML document.
/// </summary>
public static class AttributesReader
{
    private static readonly XmlSerializer Serializer =
        new(typeof(AttributesDocument));

    /// <summary>
    /// Reads an attributes.lki file and returns its attributes.
    /// </summary>
    public static IReadOnlyList<AttributeInfo> Read(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        try
        {
            var document = XDocument.Load(path);

            // Validate against the embedded Attributes schema.
            SchemaValidator.ValidateXml(
                document,
                SchemaType.Attributes);

            // Deserialise the validated document.
            using var reader = document.CreateReader();

            var result =
                (AttributesDocument)Serializer.Deserialize(reader)!;

            return result.Attributes;
        }
        catch (Exception ex) when (
            ex is XmlException
                or InvalidOperationException
                or SchemasException)
        {
            throw new SchemasException(
                $"Cannot read Attributes XML: {path}",
                ex);
        }
    }
}