using PaleyEngine.Compression;
using PaleyEngine.Database;
using PaleyEngine.StorageManager;
using PaleyEngine.Translations;
using System.Xml.Linq;

namespace PaleyEngine;

/// <summary>
/// Provides access to a PaleyEngine database and executes queries
/// against it.
///
/// A query returns a <see cref="QueryResult"/> which encapsulates
/// the resulting selection and any associated statistics.
///
/// The engine does not retain query state. Each call to Execute
/// produces an independent result.
/// </summary>
public sealed class PaleyEngine
{
    private readonly PaleyDatabase _database;

    /// <summary>
    /// Opens a PaleyEngine database.
    ///
    /// Database metadata is loaded during construction and retained
    /// for the lifetime of the engine instance.
    /// </summary>
    /// <param name="databasePath">
    /// Path to the database definition file.
    /// </param>
    public PaleyEngine(string databasePath)
    {
        ArgumentNullException.ThrowIfNull(databasePath);

        if (!File.Exists(databasePath))
        {
            throw new FileNotFoundException(
                $"The database file '{databasePath}' does not exist.");
        }

        _database = new PaleyDatabase(databasePath);
    }

    /// <summary>
    /// Executes a query and returns the resulting selection.
    ///
    /// The returned <see cref="QueryResult"/> contains both the bitmap
    /// representing the selection and any statistics generated during
    /// query execution.
    /// </summary>
    /// <param name="document">
    /// Query document conforming to the PaleyEngine count schema.
    /// </param>
    /// <returns>
    /// The query result.
    /// </returns>
    public QueryResult Execute(XDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var counter = new Counter(_database);

        return counter.Execute(document);
    }

    public ProfileResult Profile(QueryResult queryResult, string attributeName)
    {
        ArgumentNullException.ThrowIfNull(queryResult);
        ArgumentNullException.ThrowIfNull(attributeName);

        var counter = new Counter(_database);

        return counter.Profile(queryResult, attributeName);
    }

    /// <summary>
    /// Returns the non-system attributes defined by the database.
    /// The returned definitions contain only metadata required by
    /// consumers such as the API and query designer.
    /// </summary>
    /// <returns>
    /// A sequence of attribute definitions describing the available
    /// queryable attributes.
    /// </returns>
    public IEnumerable<AttributeDefinition> GetAttributes()
    {
        return _database.GetAttributes();
    }

    /// <summary>
    /// Returns the filter descriptions
    /// </summary>
    /// <returns>
    /// A sequence of filter descriptions
    /// </returns>
    public IEnumerable<string> GetFilters()
    {
        return _database.GetFilters();
    }

    /// <summary>
    /// Returns the values defined by the database for the given
    /// attribute description.
    /// The returned definitions contain only metadata required by
    /// consumers such as the API and query designer.
    /// </summary>
    /// <returns>
    /// A sequence of value definitions describing the available
    /// queryable values.
    /// </returns>
    public IEnumerable<ValueDefinition> GetValues(string attributeDescription)
    {
        return _database.GetValues(attributeDescription);
    }

    /// <summary>
    /// Enumerates the permanent URNs belonging to a selection.
    ///
    /// The returned sequence contains one URN for each record represented
    /// by the query result's bitmap.
    /// </summary>
    /// <param name="result">
    /// The query result whose selection is to be enumerated.
    /// </param>
    /// <returns>
    /// A lazy sequence of permanent URNs.
    /// </returns>
    public IEnumerable<long> GetUrns(QueryResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        return new UrnStreamer(_database).GetUrns(result);
    }

    /// <summary>
    /// Saves a new library containing reusable query logic.
    /// The library is stored alongside the current bitmap database.
    /// </summary>
    /// <param name="name">Unique library name.</param>
    /// <param name="definition">XML containing the library logic.</param>
    /// <param name="notes">Optional descriptive notes.</param>
    /// <param name="user">The user creating the library.</param>
    /// <returns>The unique identifier of the new library.</returns>
    public Guid SaveLibrary(
        string name,
        string definition,
        string? notes,
        StorageUser user)
    {
        return _database.LibraryStore.SaveLibrary(
            name,
            definition,
            notes,
            user);
    }

    /// <summary>
    /// Saves an executed query result as a Snapshot.
    ///
    /// The temporary-URN selection is translated into permanent URNs,
    /// compressed, and persisted alongside the Count XML definition.
    /// </summary>
    /// <param name="name">The unique Snapshot name.</param>
    /// <param name="definition">The Count XML definition.</param>
    /// <param name="notes">Optional descriptive notes.</param>
    /// <param name="result">The executed query result.</param>
    /// <param name="user">The user creating the Snapshot.</param>
    /// <returns>The identifier of the saved Snapshot.</returns>
    public Guid SaveSnapshot(
        string name,
        string definition,
        string? notes,
        QueryResult result,
        StorageUser user)
    {
        ArgumentNullException.ThrowIfNull(result);

        // Translate temporary URNs to permanent URNs.
        var permanentBitmap = UrnTranslator.TempToPerm(
            result.BitVector,
            _database.Info.TempPerm,
            _database.Info.MaxPermUrn);

        // Compress the permanent-URN bitmap.
        var compressedBitmap =
            BitmapCompression.Compress(permanentBitmap);

        // StorageManager persists the XML, selection count
        // and compressed permanent-URN bitmap together.
        //
        // Permanent and temporary URNs have a one-to-one mapping,
        // so translation preserves the selection count.
        return _database.SnapshotStore.SaveSnapshot(
            name,
            result.SelectionCount,
            definition,
            compressedBitmap,
            notes,
            user);
    }


    /// <summary>
    /// Retrieves a previously saved library by its unique identifier.
    /// </summary>
    /// <param name="id">The library identifier.</param>
    /// <returns>The stored library, or null if it does not exist.</returns>
    public StoredDefinition? GetLibrary(Guid id)
    {
        return _database.LibraryStore.GetLibrary(id);
    }

    /// <summary>
    /// Retrieves all libraries belonging to the current database,
    /// ordered alphabetically by name.
    /// </summary>
    /// <returns>A read-only list of stored libraries.</returns>
    public IReadOnlyList<StoredItemSummary> ListLibraries()
    {
        return _database.LibraryStore.ListLibraries();
    }

    /// <summary>
    /// Retrieves a saved Snapshot's definition, metadata and
    /// historical selection count, excluding its compressed bitmap.
    /// </summary>
    /// <param name="id">The Snapshot identifier.</param>
    /// <returns>
    /// The stored Snapshot information, or null if it does not exist.
    /// </returns>
    public StoredSnapshotInfo? GetSnapshotInfo(Guid id)
    {
        return _database.SnapshotStore.GetSnapshotInfo(id);
    }

    /// <summary>
    /// Retrieves lightweight summaries of all Snapshots belonging
    /// to the current database, ordered alphabetically by name.
    ///
    /// Count XML definitions and compressed bitmaps are not loaded.
    /// </summary>
    /// <returns>
    /// A read-only list of Snapshot summaries.
    /// </returns>
    public IReadOnlyList<StoredItemSummary> ListSnapshots()
    {
        return _database.SnapshotStore.ListSnapshots();
    }

    /// <summary>
    /// Returns the tally held in the metadata for the Attribute/Value pair
    /// </summary>
    /// <param name="attributeName"></param>
    /// <param name="valueId"></param>
    /// <returns></returns>
    public long GetValueTally(string attributeName, string valueId)
    {
        var value =  _database.GetValue(attributeName, valueId);

        return value.Tally;
    }

    /// <summary>
    /// Gets the description of the currently loaded database,
    /// as defined in info.lki.
    /// </summary>
    public string DatabaseDescription =>
        _database.Info.DatabaseDescription;
}