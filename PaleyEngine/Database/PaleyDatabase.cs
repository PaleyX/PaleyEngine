using System.Diagnostics;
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

    private ValueInfo? _universe;

    internal LibraryStore LibraryStore { get; }
    internal SnapshotStore SnapshotStore { get; }
    internal DatabaseInfo Info { get; private set; } = null!;
    private string DatabasePath { get; }

    internal PaleyDatabase(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        DatabasePath = path;

        LoadNewDatabase(path);

        // Library and Snapshot storage belongs to the currently opened bitmap database.
        // The SQLite file is created lazily on first access.
        LibraryStore = new LibraryStore(DatabaseDirectory);
        SnapshotStore = new SnapshotStore(DatabaseDirectory);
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
            var info = attribute.Value.Info;

            if (!info.IsSystem)
            {
                yield return new AttributeDefinition
                (
                    info.Id,
                    info.Name,
                    info.Group,
                    info.Type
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

    internal IEnumerable<ValueInfo> GetValueEntries(string attributeName)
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

    internal ValueInfo GetUniverse()
    {
        _universe ??= GetValue("UNIVERSE", "EVERYBODY");

        return _universe;
    }

    internal ValueInfo GetValue(string attributeName, string valueName)
    {
        ArgumentException.ThrowIfNullOrEmpty(attributeName);
        ArgumentException.ThrowIfNullOrEmpty(valueName);

        if (!_attributes.TryGetValue(attributeName, out var attribute))
        {
            throw new PaleyEngineException("Cannot find attribute: " + attributeName);
        }

        return attribute.GetValue(valueName);
    }

    internal ValueInfo? GetFilter(string filter)
    {
        // get attribute id
        var attribute = _attributes.FirstOrDefault(a => string.Compare(a.Key, "Filter", true) == 0);
        if (attribute.Value == null || attribute.Key == null)
            return null;

        return attribute.Value.Values.FirstOrDefault(v => string.Compare(v.Description, filter, true) == 0);
    }

    private void LoadAttributes()
    {
        Debug.Assert(
            _attributes.Count == 0,
            "Attributes dictionary should be empty before loading attributes.");

        try
        {
            var pathname = GetPath("attributes.lki");

            // Load validated, strongly typed attribute metadata.
            var attributes = XmlDataReader.ReadAttributes(pathname);

            // Create engine entries that manage their associated values.
            foreach (var info in attributes)
            {
                var entry = new AttributeEntry(info);

                _attributes.Add(info.Name, entry);
            }
        }
        catch (Exception ex)
        {
            throw new PaleyEngineException(
                "Cannot load attributes: " + ex.Message,
                ex);
        }
    }

    private void LoadValues()
    {
        try
        {
            var pathname = GetPath("values.lki");

            // Load validated, strongly typed values.
            var values = XmlDataReader.ReadValues(pathname);

            // Build an ID-based lookup once, avoiding a linear
            // attribute search for every value.
            var attributesById = _attributes.Values
                .ToDictionary(attribute => attribute.Info.Id);

            foreach (var value in values)
            {
                if (!attributesById.TryGetValue(
                        value.AttributeId,
                        out var attribute))
                {
                    throw new PaleyEngineException(
                        $"Cannot find AttributeId {value.AttributeId} loading values");
                }

                attribute.AddValue(value);
            }
        }
        catch (Exception ex)
        {
            throw new PaleyEngineException(
                "Cannot load values: " + ex.Message,
                ex);
        }
    }

    private void GetDatabaseInfo()
    {
        try
        {
            Info = XmlDataReader.ReadInfo(DatabasePath);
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

