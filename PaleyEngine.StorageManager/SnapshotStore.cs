using Microsoft.Data.Sqlite;
using PaleyEngine.Schemas;
using System.Xml;
using System.Xml.Linq;

namespace PaleyEngine.StorageManager;

/// <summary>
/// Manages persistent storage of query Snapshots.
/// Snapshot definitions and compressed bitmaps are stored
/// independently of the query engine.
/// </summary>
public sealed class SnapshotStore
{
    private readonly string _connectionString;

    public SnapshotStore(string databaseDirectory)
    {
        _connectionString = Tools.CreateConnectionString(databaseDirectory);
    }

    /// <summary>
    /// Initialises the SQLite database and creates the
    /// Snapshots table if it does not already exist.
    /// </summary>
    public void Initialise()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText =
            """
            CREATE TABLE IF NOT EXISTS Snapshots
            (
                Id              TEXT PRIMARY KEY,
                Name            TEXT NOT NULL UNIQUE COLLATE NOCASE,
                Count           INTEGER NOT NULL,
                Definition      TEXT NOT NULL,
                Bitmap          BLOB NOT NULL,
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
    /// Saves a new Snapshot containing its Count XML definition
    /// and compressed permanent-URN bitmap.
    /// </summary>
    /// <param name="name">The unique Snapshot name.</param>
    /// <param name="count">The selection count.</param>
    /// <param name="definition">The Count XML definition.</param>
    /// <param name="bitmap">The compressed permanent-URN bitmap.</param>
    /// <param name="notes">Optional descriptive notes.</param>
    /// <param name="user">The user creating the Snapshot.</param>
    /// <returns>The unique identifier assigned to the Snapshot.</returns>
    public Guid SaveSnapshot(
        string name,
        long count,
        string definition,
        byte[] bitmap,
        string? notes,
        StorageUser user)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentNullException.ThrowIfNull(bitmap);
        ArgumentNullException.ThrowIfNull(user);

        ValidateSnapshotDefinition(definition);
        Initialise();

        var id = Guid.NewGuid();
        var now = DateTime.UtcNow.ToString("O");

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText =
            """
            INSERT INTO Snapshots
            (
                Id,
                Name,
                Count,
                Definition,
                Bitmap,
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
                $count,
                $definition,
                $bitmap,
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
        command.Parameters.AddWithValue("$count", count);
        command.Parameters.AddWithValue("$definition", definition);
        command.Parameters.AddWithValue("$bitmap", bitmap);
        command.Parameters.AddWithValue(
            "$notes",
            (object?)notes ?? DBNull.Value);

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
            throw new StorageManagerException(
                $"A Snapshot named '{name}' already exists.",
                ex);
        }

        return id;
    }

    /// <summary>
    /// Validates the Count XML before persisting a Snapshot.
    /// </summary>
    private static void ValidateSnapshotDefinition(string definition)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(definition);

        try
        {
            var document = XDocument.Parse(
                definition,
                LoadOptions.None);

            SchemaValidator.ValidateXml(
                document,
                SchemaType.Count);
        }
        catch (Exception ex) when (
            ex is XmlException or SchemasException)
        {
            throw new StorageManagerException(
                "Invalid Snapshot Count XML definition.",
                ex);
        }
    }

    /// <summary>
    /// Retrieves the compressed bitmap belonging to a saved Snapshot.
    /// The bitmap is returned as opaque bytes without decompression
    /// or interpretation by StorageManager.
    /// </summary>
    /// <param name="id">The unique identifier of the Snapshot.</param>
    /// <returns>
    /// The compressed bitmap, or null if the Snapshot does not exist.
    /// </returns>
    public byte[]? GetBitmap(Guid id)
    {
        Initialise();

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText =
            """
        SELECT Bitmap
        FROM Snapshots
        WHERE Id = $id;
        """;

        command.Parameters.AddWithValue("$id", id.ToString());

        return command.ExecuteScalar() as byte[];
    }

    /// <summary>
    /// Retrieves all stored Snapshots as lightweight summaries,
    /// ordered alphabetically by name.
    ///
    /// Count XML definitions and compressed bitmaps are not loaded.
    /// </summary>
    /// <returns>
    /// A read-only list of Snapshot summaries.
    /// </returns>
    public IReadOnlyList<StoredItemSummary> ListSnapshots()
    {
        Initialise();

        var snapshots = new List<StoredItemSummary>();

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText =
            """
        SELECT
            Id,
            Name,
            ModifiedAt,
            ModifiedBy,
            ModifiedByName
        FROM Snapshots
        ORDER BY Name COLLATE NOCASE;
        """;

        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            var modifiedBy = new StorageUser(
                reader.GetString(3),
                reader.GetString(4));

            snapshots.Add(
                new StoredItemSummary(
                    Guid.Parse(reader.GetString(0)),
                    reader.GetString(1),
                    DateTime.Parse(
                        reader.GetString(2),
                        null,
                        System.Globalization.DateTimeStyles.RoundtripKind),
                    modifiedBy));
        }

        return snapshots;
    }

    /// <summary>
    /// Retrieves a saved Snapshot's definition, metadata and
    /// historical selection count, excluding its compressed bitmap.
    /// Returns null if the Snapshot does not exist.
    /// </summary>
    /// <param name="id">The unique Snapshot identifier.</param>
    /// <returns>
    /// The stored Snapshot information, or null if not found.
    /// </returns>
    public StoredSnapshotInfo? GetSnapshotInfo(Guid id)
    {
        Initialise();

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText =
            """
        SELECT
            Id,
            Name,
            Count,
            Definition,
            Notes,
            CreatedAt,
            CreatedBy,
            CreatedByName,
            ModifiedAt,
            ModifiedBy,
            ModifiedByName
        FROM Snapshots
        WHERE Id = $id;
        """;

        command.Parameters.AddWithValue("$id", id.ToString());

        using var reader = command.ExecuteReader();

        if (!reader.Read())
        {
            return null;
        }

        var createdBy = new StorageUser(
            reader.GetString(6),
            reader.GetString(7));

        var modifiedBy = new StorageUser(
            reader.GetString(9),
            reader.GetString(10));

        return new StoredSnapshotInfo(
            Guid.Parse(reader.GetString(0)),
            reader.GetString(1),
            reader.GetString(3),
            reader.IsDBNull(4) ? null : reader.GetString(4),
            DateTime.Parse(
                reader.GetString(5),
                null,
                System.Globalization.DateTimeStyles.RoundtripKind),
            createdBy,
            DateTime.Parse(
                reader.GetString(8),
                null,
                System.Globalization.DateTimeStyles.RoundtripKind),
            modifiedBy,
            reader.GetInt64(2));
    }
}