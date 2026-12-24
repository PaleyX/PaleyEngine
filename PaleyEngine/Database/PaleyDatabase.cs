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

    internal PaleyDatabase(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        DatabasePath = path;

        LoadNewDatabase(path);

        // counts for properties display
        AttributeCount = _attributes.Count;
        ValuesCount = _attributes.Sum(a => a.Value.Values.Count());
        InfoCount = _attributes.Sum(a => a.Value.Values.Sum(v => v.Tally));

        // Library storage belongs to the currently opened bitmap database.
        // The SQLite file is created lazily on first access.
        LibraryStore = new LibraryStore(DatabaseDirectory);
    }

    internal LibraryStore LibraryStore { get; }

    internal int FileLength { get; private set; }
    internal int BitmapLength { get; private set; }
    internal string BitmapVersion { get; private set; }
    public string DatabaseDescription { get; private set; }
    internal string DatabaseVersion { get; private set; }
    internal string DataFile { get; private set; }
    internal int FileSplit { get; private set; }
    internal int MaxPermUrn { get; private set; }
    internal int MaxTempUrn { get; private set; }
    internal string PermTemp { get; private set; }
    internal string TempPerm { get; private set; }
    internal string Indexer { get; private set; }

    internal long AttributeCount { get; private set; }
    internal long ValuesCount { get; private set; }
    internal long InfoCount { get; private set; }

    private string DatabasePath { get; }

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
            var document = XDocument.Load(DatabasePath);

            SchemaValidator.ValidateXml(document, SchemaType.Info);

            BitmapLength = Tools.GetInfo<int>(document, "BitmapLength");
            BitmapVersion = Tools.GetInfo<string>(document, "BitmapVersion");
            DatabaseDescription = Tools.GetInfo<string>(document, "DatabaseDescription");
            DatabaseVersion = Tools.GetInfo<string>(document, "DatabaseVersion");
            DataFile = Tools.GetInfo<string>(document, "DataFile");
            FileLength = Tools.GetInfo<int>(document, "FileLength");
            FileSplit = Tools.GetInfo<int>(document, "FileSplit");
            MaxPermUrn = Tools.GetInfo<int>(document, "MaxPermUrn");
            MaxTempUrn = Tools.GetInfo<int>(document, "MaxTempUrn");
            PermTemp = Tools.GetInfo<string>(document, "PermTemp");
            TempPerm = Tools.GetInfo<string>(document, "TempPerm");

            ValidateInfo();
        }
        catch (Exception e)
        {
            throw new PaleyEngineException("Cannot get database info: " + e.Message);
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

        DataFile = Tools.GetPath(DatabaseDirectory, DataFile);
        PermTemp = Tools.GetPath(DatabaseDirectory, PermTemp);
        TempPerm = Tools.GetPath(DatabaseDirectory, TempPerm);

        if (FileSplit == 0)
            throw new PaleyEngineException("Bad file split in info");

        if (BitmapLength == 0)
            throw new PaleyEngineException("Bad bitmap length in info");

        if (FileLength == 0)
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

