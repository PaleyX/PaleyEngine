using Microsoft.Data.Sqlite;
using System.Xml;
using System.Xml.Linq;
using PaleyEngine.Schemas;

namespace PaleyEngine.StorageManager;

public sealed class LibraryStore
{
    private readonly string _databasePath;
    private readonly string _connectionString;

    public LibraryStore(string databaseDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseDirectory);

        _databasePath = Path.Combine(
            databaseDirectory,
            "libraries.db");

        _connectionString = $"Data Source={_databasePath};Pooling=False";
    }

    /// <summary>
    /// Saves a new library definition to the database.
    /// </summary>
    /// <param name="name">The unique name of the library.</param>
    /// <param name="definition">The library's XML definition.</param>
    /// <param name="notes">Optional descriptive notes.</param>
    /// <param name="user">The user creating the library.</param>
    /// <returns>The unique identifier assigned to the library.</returns>
    public Guid SaveLibrary(
        string name,
        string definition,
        string? notes,
        StorageUser user)
    {
        ValidateLibraryDefinition(definition);
        Initialise();

        var id = Guid.NewGuid();
        var now = DateTime.UtcNow.ToString("O");

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText =
            """
            INSERT INTO Libraries
            (
                Id,
                Name,
                Definition,
                Notes,
                CreatedAt,
                CreatedBy,
                CreatedByName,
                ModifiedAt,
                ModifiedBy,
                ModifiedByName
            )
            VALUES
            (
                $id,
                $name,
                $definition,
                $notes,
                $createdAt,
                $createdBy,
                $createdByName,
                $modifiedAt,
                $modifiedBy,
                $modifiedByName
            );
            """;

        command.Parameters.AddWithValue("$id", id.ToString());
        command.Parameters.AddWithValue("$name", name.Trim());
        command.Parameters.AddWithValue("$definition", definition);
        command.Parameters.AddWithValue("$notes", (object?)notes ?? DBNull.Value);

        command.Parameters.AddWithValue("$createdAt", now);
        command.Parameters.AddWithValue("$createdBy", user.Id);
        command.Parameters.AddWithValue("$createdByName", user.DisplayName);

        command.Parameters.AddWithValue("$modifiedAt", now);
        command.Parameters.AddWithValue("$modifiedBy", user.Id);
        command.Parameters.AddWithValue("$modifiedByName", user.DisplayName);

        try
        {
            command.ExecuteNonQuery();
        }
        catch (SqliteException ex)
            when (ex.SqliteExtendedErrorCode == 2067)
        {
            // SQLITE_CONSTRAINT_UNIQUE:
            // A Library with this name already exists.
            // Translate the SQLite-specific exception into
            // a StorageManager exception.
            throw new StorageManagerException(
                $"A Library named '{name}' already exists.",
                ex);
        }

        return id;
    }

    /// <summary>
    /// Validates a Library's XML definition before persistence.
    /// Converts XML and schema validation failures into
    /// StorageManager exceptions.
    /// </summary>
    private static void ValidateLibraryDefinition(string definition)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(definition);

        try
        {
            var document = XDocument.Parse(
                definition,
                LoadOptions.None);

            SchemaValidator.ValidateXml(
                document,
                SchemaType.Library);
        }
        catch (Exception ex) when (
            ex is XmlException or SchemasException)
        {
            throw new StorageManagerException(
                "Invalid Library XML definition.",
                ex);
        }
    }

    /// <summary>
    /// Initialises the SQLite database and creates the
    /// Libraries table if it does not already exist.
    /// </summary>
    public void Initialise()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText =
            """
            CREATE TABLE IF NOT EXISTS Libraries
            (
                Id              TEXT PRIMARY KEY,
                Name            TEXT NOT NULL UNIQUE COLLATE NOCASE,
                Definition      TEXT NOT NULL,
                Notes           TEXT,
                CreatedAt       TEXT NOT NULL,
                CreatedBy       TEXT NOT NULL,
                CreatedByName   TEXT NOT NULL,
                ModifiedAt      TEXT NOT NULL,
                ModifiedBy      TEXT NOT NULL,
                ModifiedByName  TEXT NOT NULL
            );
            """;

        command.ExecuteNonQuery();
    }

    /// <summary>
    /// Retrieves a stored library by its unique identifier.
    /// Returns null if the library does not exist.
    /// </summary>
    /// <param name="id">The unique identifier of the library.</param>
    /// <returns>
    /// The stored library, or null if no matching library exists.
    /// </returns>
    public StoredLibrary? GetLibrary(Guid id)
    {
        Initialise();

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();

        // Retrieve all persisted library properties.
        command.CommandText =
            """
            SELECT
                Id,
                Name,
                Definition,
                Notes,
                CreatedAt,
                CreatedBy,
                CreatedByName,
                ModifiedAt,
                ModifiedBy,
                ModifiedByName
            FROM Libraries
            WHERE Id = $id;
            """;

        command.Parameters.AddWithValue("$id", id.ToString());

        using var reader = command.ExecuteReader();

        // A missing library is a normal lookup result.
        if (!reader.Read())
            return null;

        // Reconstruct the creator and last editor identities
        // from their separately stored database columns.
        var createdBy = new StorageUser(
            reader.GetString(5),
            reader.GetString(6));

        var modifiedBy = new StorageUser(
            reader.GetString(8),
            reader.GetString(9));

        // Convert the persisted UTC timestamps back to DateTime.
        return new StoredLibrary(
            Guid.Parse(reader.GetString(0)),
            reader.GetString(1),
            reader.GetString(2),
            reader.IsDBNull(3) ? null : reader.GetString(3),
            DateTime.Parse(
                reader.GetString(4),
                null,
                System.Globalization.DateTimeStyles.RoundtripKind),
            createdBy,
            DateTime.Parse(
                reader.GetString(7),
                null,
                System.Globalization.DateTimeStyles.RoundtripKind),
            modifiedBy);
    }

    /// <summary>
    /// Retrieves all stored libraries, ordered alphabetically by name.
    /// Returns an empty list when no libraries exist.
    /// </summary>
    /// <returns>
    /// A read-only list of stored library definitions.
    /// </returns>
    public IReadOnlyList<StoredLibrary> ListLibraries()
    {
        // Ensure the database and Libraries table exist.
        Initialise();

        var libraries = new List<StoredLibrary>();

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();

        // Retrieve all libraries in case-insensitive name order.
        command.CommandText =
            """
            SELECT
                Id,
                Name,
                Definition,
                Notes,
                CreatedAt,
                CreatedBy,
                CreatedByName,
                ModifiedAt,
                ModifiedBy,
                ModifiedByName
            FROM Libraries
            ORDER BY Name COLLATE NOCASE;
            """;

        using var reader = command.ExecuteReader();

        // Convert each database row into a StoredLibrary record.
        while (reader.Read())
        {
            var createdBy = new StorageUser(
                reader.GetString(5),
                reader.GetString(6));

            var modifiedBy = new StorageUser(
                reader.GetString(8),
                reader.GetString(9));

            var library = new StoredLibrary(
                Guid.Parse(reader.GetString(0)),
                reader.GetString(1),
                reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                DateTime.Parse(
                    reader.GetString(4),
                    null,
                    System.Globalization.DateTimeStyles.RoundtripKind),
                createdBy,
                DateTime.Parse(
                    reader.GetString(7),
                    null,
                    System.Globalization.DateTimeStyles.RoundtripKind),
                modifiedBy);

            libraries.Add(library);
        }

        return libraries;
    }
}