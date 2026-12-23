using PaleyEngine.Database;
using PaleyEngine.StorageManager;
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
    private readonly LibraryStore _libraryStore;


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

        // Library storage belongs to the currently opened bitmap database.
        // The SQLite file is created lazily on first access.
        _libraryStore = new LibraryStore(_database.DatabaseDirectory);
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
        return _libraryStore.SaveLibrary(
            name,
            definition,
            notes,
            user);
    }

    /// <summary>
    /// Retrieves a previously saved library by its unique identifier.
    /// </summary>
    /// <param name="id">The library identifier.</param>
    /// <returns>The stored library, or null if it does not exist.</returns>
    public StoredLibrary? GetLibrary(Guid id)
    {
        return _libraryStore.GetLibrary(id);
    }

    /// <summary>
    /// Retrieves all libraries belonging to the current database,
    /// ordered alphabetically by name.
    /// </summary>
    /// <returns>A read-only list of stored libraries.</returns>
    public IReadOnlyList<StoredLibrary> ListLibraries()
    {
        return _libraryStore.ListLibraries();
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
}