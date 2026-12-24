using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;

namespace PaleyEngine.Schemas;

/// <summary>
/// Loads, validates and deserialises a bitmap database's Info XML.
/// </summary>
public static class DatabaseInfoReader
{
    private static readonly XmlSerializer Serializer =
        new(typeof(DatabaseInfo));

    /// <summary>
    /// Reads an Info XML file and returns its typed contents.
    /// </summary>
    public static DatabaseInfo Read(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        try
        {
            var document = XDocument.Load(path);

            // Validate against the embedded Info schema.
            SchemaValidator.ValidateXml(
                document,
                SchemaType.Info);

            // Deserialise the validated document.
            using var reader = document.CreateReader();

            return (DatabaseInfo)Serializer.Deserialize(reader)!;
        }
        catch (Exception ex) when (
            ex is XmlException
                or InvalidOperationException
                or SchemasException)
        {
            throw new SchemasException(
                $"Cannot read database Info XML: {path}",
                ex);
        }
    }
}