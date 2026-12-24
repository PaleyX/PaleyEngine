using System.Collections.Concurrent;
using System.Reflection;
using System.Xml.Linq;
using System.Xml.Schema;

namespace PaleyEngine.Database;

/// <summary>
/// Shared database utilities, including cached XML schema
/// validation and database file handling.
/// </summary>
internal static class Tools
{
    // Each schema is loaded and compiled once, on first use.
    // Lazy<T> ensures thread-safe initialisation.
    private static readonly ConcurrentDictionary<string, Lazy<XmlSchemaSet>>
        SchemaCache = new();

    /// <summary>
    /// Validates an XML document against a cached, compiled schema.
    /// </summary>
    internal static void ValidateXml(XDocument document, string schemaPath)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentException.ThrowIfNullOrEmpty(schemaPath);

        var schemaSet = SchemaCache.GetOrAdd(
            schemaPath,
            path => new Lazy<XmlSchemaSet>(
                () => CreateSchemaSet(path))).Value;

        document.Validate(
            schemaSet,
            SchemaValidationEventHandler);
    }

    /// <summary>
    /// Loads a schema from embedded resources, resolves any
    /// shared selection definitions, and compiles it.
    ///
    /// Called only once per schema by the cache.
    /// </summary>
    private static XmlSchemaSet CreateSchemaSet(string schemaPath)
    {
        var assembly = Assembly.GetExecutingAssembly();

        using var schemaStream =
            assembly.GetManifestResourceStream(schemaPath)
            ?? throw new PaleyEngineException(
                $"Cannot find schema resource: {schemaPath}");

        var schema = XmlSchema.Read(
            schemaStream,
            SchemaValidationEventHandler)
            ?? throw new PaleyEngineException(
                $"Cannot read schema: {schemaPath}");

        // Resolve shared schemas embedded in the assembly.
        // Schemas without includes (e.g. AttributesSchema)
        // require no additional processing.
        foreach (var include in schema.Includes.OfType<XmlSchemaInclude>())
        {
            if (include.SchemaLocation != "SelectionSchema.xsd")
            {
                continue;
            }

            const string selectionSchemaPath =
                "PaleyEngine.Xml.SelectionSchema.xsd";

            using var selectionStream =
                assembly.GetManifestResourceStream(selectionSchemaPath)
                ?? throw new PaleyEngineException(
                    $"Cannot find schema resource: {selectionSchemaPath}");

            include.Schema = XmlSchema.Read(
                selectionStream,
                SchemaValidationEventHandler)
                ?? throw new PaleyEngineException(
                    $"Cannot read schema: {selectionSchemaPath}");
        }

        // Prevent filesystem or network resolution.
        // All required schemas must be embedded resources.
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
    /// Converts schema validation errors into engine exceptions.
    /// </summary>
    private static void SchemaValidationEventHandler(
        object? sender,
        ValidationEventArgs e)
    {
        throw new PaleyEngineException(
            "Schema validation error: " + e.Message);
    }

    /// <summary>
    /// Retrieves a named value from an XML document.
    /// </summary>
    internal static T GetInfo<T>(XDocument document, string name)
    {
        try
        {
            return (T)Convert.ChangeType(
                document.Descendants(name).First().Value,
                typeof(T));
        }
        catch
        {
            throw new PaleyEngineException(
                "Cannot find element: " + name);
        }
    }

    /// <summary>
    /// Returns the full path of an existing database file.
    /// </summary>
    internal static string GetPath(string directory, string filename)
    {
        ArgumentException.ThrowIfNullOrEmpty(directory);
        ArgumentException.ThrowIfNullOrEmpty(filename);

        var path = Path.Combine(directory, filename);

        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                $"File not found: {path}");
        }

        return path;
    }
}