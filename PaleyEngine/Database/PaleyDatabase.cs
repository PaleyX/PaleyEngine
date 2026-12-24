using System.Diagnostics;
using System.Xml.Linq;
using PaleyEngine.StorageManager;
using PaleyEngine.Schemas;

namespace PaleyEngine.Database;

/// <summary>
/// Represents the loaded database definition, including metadata,
/// attributes, values and file locations required for query
/// execution.
///
/// This type is an internal implementation detail and is not
/// exposed through the public API.
/// </summary>
internal class PaleyDatabase
{
    private readonly Dictionary<string, AttributeEntry> _attributes
        = new(StringComparer.OrdinalIgnoreCase);

    private ValueEntry? _universe;

    internal LibraryStore LibraryStore { get; }
    internal DatabaseInfo Info { get; private set; } = null!;
    private string DatabasePath { get; }

    internal PaleyDatabase(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        DatabasePath = path;

        LoadNewDatabase(path);

        // Library storage belongs to the currently opened bitmap database.
        // The SQLite file is created lazily on first access.
        LibraryStore = new LibraryStore(DatabaseDirectory);
    }

    /// <summary>
    /// Directory containing the bitmap database and its associated files.
    /// This is also the location used for Library and Entity storage.
    /// </summary>
    internal string DatabaseDirectory =>
        Path.GetDirectoryName(Path.GetFullPath(DatabasePath))!;

    public IEnumerable<AttributeDefinition> GetAttributes()
    {
        foreach (var attribute in _attributes)
        {
            if (!attribute.Value.IsSystem)
            {
                yield return new AttributeDefinition
                (
                    attribute.Value.Id,
                    attribute.Value.Description,
                    attribute.Value.Group,
                    attribute.Value.Type
                );
            }
        }
    }

    public IEnumerable<string> GetFilters()
    {
        if (_attributes.TryGetValue("Filter", out var attribute))
        {
            foreach (var item in attribute.Values)
            {
                yield return item.Description;
            }
        }
    }

    public IEnumerable<ValueDefinition> GetValues(string attributeName)
    {
        return GetValueEntries(attributeName).Select(value => new ValueDefinition
        (
            value.Value,
            value.Description,
            value.Tally
        ));
    }

    internal IEnumerable<ValueEntry> GetValueEntries(string attributeName)
    {
        if (!_attributes.TryGetValue(attributeName, out var attribute))
        {
            throw new PaleyEngineException($"Unable to find attribute: {attributeName}");
        }

        return attribute.Values;
    }

    private void LoadNewDatabase(string path)
    {
        _attributes.Clear();

        try
        {
            LoadAttributes();
            LoadValues();
            GetDatabaseInfo();
        }
        catch(Exception ex)
        {
            throw new PaleyEngineException($"Failed to load the database from '{path}'.", ex);
        }
    }

    internal ValueEntry GetUniverse()
    {
        _universe ??= GetValue("UNIVERSE", "EVERYBODY");

        return _universe;
    }

    internal ValueEntry GetValue(string attributeName, string valueName)
    {
        ArgumentException.ThrowIfNullOrEmpty(attributeName);
        ArgumentException.ThrowIfNullOrEmpty(valueName);

        if (!_attributes.TryGetValue(attributeName, out var attribute))
        {
            throw new PaleyEngineException("Cannot find attribute: " + attributeName);
        }

        return attribute.GetValue(valueName);
    }

    internal ValueEntry? GetFilter(string filter)
    {
        // get attribute id
        var attribute = _attributes.FirstOrDefault(a => string.Compare(a.Key, "Filter", true) == 0);
        if (attribute.Value == null || attribute.Key == null)
            return null;

        return attribute.Value.Values.FirstOrDefault(v => string.Compare(v.Description, filter, true) == 0);
    }

    private void LoadAttributes()
    {
        Debug.Assert(_attributes.Count == 0, "Attributes dictionary should be empty before loading attributes.");

        try
        {
            var pathname = GetPath("attributes.lki");

            var document = XDocument.Load(pathname);

            SchemaValidator.ValidateXml(document, SchemaType.Attributes);

            var attributes = from a in document.Descendants("Attribute")
                             select new AttributeEntry(a);

            // Add the attributes to the dictionary
            attributes.ToList().ForEach(a => _attributes.Add(a.Description, a));
        }
        catch (Exception e)
        {
            throw new PaleyEngineException("Cannot load attributes: " + e.Message, e);
        }
    }

    private void LoadValues()
    {
        try
        {
            var pathname = GetPath("values.lki");

            var document = XDocument.Load(pathname);

            SchemaValidator.ValidateXml(document, SchemaType.Values);

            var values = from e in document.Descendants("Value")
                         select
                         (
                            value: new ValueEntry(e),
                            attributeId: Convert.ToInt32(e.Attribute("id")!.Value)
                         );


            foreach (var value in values)
            {
                var attribute = _attributes.FirstOrDefault(a => a.Value.Id == value.attributeId);
                if (attribute.Key == null || attribute.Value == null)
                {
                    throw new PaleyEngineException($"Cannot find AttributeId {value.attributeId} loading values");
                }

                attribute.Value.AddValue(value.value);
            }
        }
        catch (Exception e)
        {
            throw new PaleyEngineException("Cannot load values: " + e.Message, e);
        }
    }

    private void GetDatabaseInfo()
    {
        try
        {
            Info = DatabaseInfoReader.Read(DatabasePath);

            ValidateInfo();
        }
        catch (Exception ex)
        {
            throw new PaleyEngineException("Cannot get database info: " + ex.Message, ex);
        }
    }

    private string GetPath(string filename)
    {
        var path = Path.Combine(DatabaseDirectory, filename);

        if(!File.Exists(path))
        {
            throw new PaleyEngineException($"File '{filename}' not found in the database directory.");
        }

        return path;
    }

    private void ValidateInfo()
    {
        if (DatabaseDirectory == null)
        {
            throw new PaleyEngineException("Cannot get directory name from: " + DatabasePath);
        }

        Info.DataFile = Tools.GetPath(DatabaseDirectory, Info.DataFile);
        Info.PermTemp = Tools.GetPath(DatabaseDirectory, Info.PermTemp);
        Info.TempPerm = Tools.GetPath(DatabaseDirectory, Info.TempPerm);

        if (Info.FileSplit == 0)
            throw new PaleyEngineException("Bad file split in info");

        if (Info.BitmapLength == 0)
            throw new PaleyEngineException("Bad bitmap length in info");

        if (Info.FileLength == 0)
            throw new PaleyEngineException("Bad file length in info");
    }
}

public sealed record AttributeDefinition(
    int Id,
    string Name,
    string? Group,
    string Type);

public sealed record ValueDefinition(
    string Value,
    string Description,
    long Tally);

