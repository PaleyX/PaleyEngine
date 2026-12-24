using System.Collections.Concurrent;
using System.Reflection;
using System.Xml.Linq;
using System.Xml.Schema;

namespace PaleyEngine.Schemas;

/// <summary>
/// Validates XML documents against cached, embedded XSD schemas.
/// </summary>
public static class SchemaValidator
{
    private const string ResourcePrefix = "PaleyEngine.Schemas.Xml.";

    // Each schema is loaded and compiled only once.
    // Lazy<T> provides thread-safe initialisation.
    private static readonly ConcurrentDictionary<string, Lazy<XmlSchemaSet>>
        SchemaCache = new();

    /// <summary>
    /// Validates an XML document against an embedded schema.
    /// </summary>
    public static void ValidateXml(XDocument document, SchemaType schemaType)
    {
        ArgumentNullException.ThrowIfNull(document);

        var schemaPath = schemaType switch
        {
            SchemaType.Count => "PaleyEngine.Schemas.Xml.CountSchema.xsd",
            SchemaType.Library => "PaleyEngine.Schemas.Xml.LibrarySchema.xsd",
            SchemaType.Attributes => "PaleyEngine.Schemas.Xml.AttributesSchema.xsd",
            SchemaType.Values => "PaleyEngine.Schemas.Xml.ValuesSchema.xsd",
            SchemaType.Info => "PaleyEngine.Schemas.Xml.InfoSchema.xsd",
            _ => throw new ArgumentOutOfRangeException(nameof(schemaType))
        };

        var schemaSet = SchemaCache.GetOrAdd(
            schemaPath,
            path => new Lazy<XmlSchemaSet>(
                () => CreateSchemaSet(path))).Value;

        document.Validate(
            schemaSet,
            SchemaValidationEventHandler);
    }

    /// <summary>
    /// Loads and compiles an embedded schema, resolving its includes.
    /// </summary>
    private static XmlSchemaSet CreateSchemaSet(string schemaPath)
    {
        var assembly = typeof(SchemaValidator).Assembly;

        var schema = LoadSchema(assembly, schemaPath);

        var schemaSet = new XmlSchemaSet
        {
            XmlResolver = null
        };

        schemaSet.ValidationEventHandler +=
            SchemaValidationEventHandler;

        schemaSet.Add(schema);
        schemaSet.Compile();

        return schemaSet;
    }

    /// <summary>
    /// Loads an embedded schema and recursively resolves its includes.
    /// </summary>
    private static XmlSchema LoadSchema(
        Assembly assembly,
        string schemaPath)
    {
        using var schemaStream =
            assembly.GetManifestResourceStream(schemaPath)
            ?? throw new SchemasException(
                $"Cannot find schema resource: {schemaPath}");

        var schema = XmlSchema.Read(
            schemaStream,
            SchemaValidationEventHandler)
            ?? throw new SchemasException(
                $"Cannot read schema: {schemaPath}");

        foreach (var include in schema.Includes.OfType<XmlSchemaInclude>())
        {
            if (string.IsNullOrWhiteSpace(include.SchemaLocation))
            {
                continue;
            }

            var includedSchemaPath =
                ResourcePrefix + include.SchemaLocation;

            include.Schema = LoadSchema(
                assembly,
                includedSchemaPath);
        }

        return schema;
    }

    /// <summary>
    /// Converts schema validation errors into SchemasException.
    /// </summary>
    private static void SchemaValidationEventHandler(
        object? sender,
        ValidationEventArgs e)
    {
        throw new SchemasException(
            "Schema validation error: " + e.Message);
    }
}