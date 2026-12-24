using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;

namespace PaleyEngine.Schemas;

/// <summary>
/// Loads, validates and deserialises supported XML documents.
/// </summary>
public static class XmlDataReader
{
    /// <summary>
    /// Reads database information.
    /// </summary>
    public static DatabaseInfo ReadInfo(string path)
    {
        return Read<DatabaseInfo>(
            path,
            SchemaType.Info);
    }

    /// <summary>
    /// Reads attribute definitions.
    /// </summary>
    public static IReadOnlyList<AttributeInfo> ReadAttributes(string path)
    {
        var document = Read<AttributesDocument>(
            path,
            SchemaType.Attributes);

        return document.Attributes;
    }

    /// <summary>
    /// Reads value definitions from values.lki.
    /// </summary>
    public static IReadOnlyList<ValueInfo> ReadValues(string path)
    {
        var document = Read<ValuesDocument>(
            path,
            SchemaType.Values);

        return document.Values;
    }


    /// <summary>
    /// Loads, validates and deserialises an XML document.
    /// </summary>
    private static T Read<T>(string path, SchemaType schemaType)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        try
        {
            var document = XDocument.Load(path);

            // Validate against the embedded schema.
            SchemaValidator.ValidateXml(
                document,
                schemaType);

            // Deserialise the validated document.
            var serializer = new XmlSerializer(typeof(T));

            using var reader = document.CreateReader();

            return (T)serializer.Deserialize(reader)!;
        }
        catch (Exception ex) when (
            ex is XmlException
                or InvalidOperationException
                or SchemasException)
        {
            throw new SchemasException(
                $"Cannot read XML: {path}",
                ex);
        }
    }
}