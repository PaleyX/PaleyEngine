using Microsoft.Data.Sqlite;

namespace PaleyEngine.StorageManager.Tests;

public sealed class SnapshotStoreTests
{
    [Fact]
    public void Initialise_CreatesDatabaseAndSnapshotsTable()
    {
        var directory = CreateTemporaryDirectory();

        try
        {
            var store = new SnapshotStore(directory);
            store.Initialise();

            var databasePath = Path.Combine(directory, "libraries.db");
            Assert.True(File.Exists(databasePath));

            using var connection = OpenConnection(directory);
            using var command = connection.CreateCommand();

            command.CommandText =
                """
                SELECT COUNT(*)
                FROM sqlite_master
                WHERE type = 'table'
                  AND name = 'Snapshots';
                """;

            Assert.Equal(1, Convert.ToInt32(command.ExecuteScalar()));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void SaveSnapshot_InsertsSnapshotIntoDatabase()
    {
        var directory = CreateTemporaryDirectory();

        try
        {
            var store = new SnapshotStore(directory);
            var user = CreateUser();

            var id = store.SaveSnapshot(
                "Test Snapshot",
                CountDefinition,
                TestBitmap,
                "A test snapshot",
                user);

            Assert.NotEqual(Guid.Empty, id);

            // Saving should initialise the database automatically.
            Assert.True(File.Exists(
                Path.Combine(directory, "libraries.db")));

            using var connection = OpenConnection(directory);
            using var command = connection.CreateCommand();

            command.CommandText =
                """
                SELECT
                    Name,
                    Definition,
                    Bitmap,
                    Notes,
                    CreatedAt,
                    ModifiedAt,
                    CreatedBy,
                    CreatedByName,
                    ModifiedBy,
                    ModifiedByName
                FROM Snapshots
                WHERE Id = $id;
                """;

            command.Parameters.AddWithValue("$id", id.ToString());

            using var reader = command.ExecuteReader();

            Assert.True(reader.Read());

            Assert.Equal("Test Snapshot", reader.GetString(0));
            Assert.Equal(CountDefinition, reader.GetString(1));
            Assert.Equal(TestBitmap, reader.GetFieldValue<byte[]>(2));
            Assert.Equal("A test snapshot", reader.GetString(3));

            // A new Snapshot has identical creation and modification times.
            Assert.Equal(reader.GetString(4), reader.GetString(5));

            Assert.Equal(user.Id, reader.GetString(6));
            Assert.Equal(user.DisplayName, reader.GetString(7));
            Assert.Equal(user.Id, reader.GetString(8));
            Assert.Equal(user.DisplayName, reader.GetString(9));

            Assert.False(reader.Read());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void SaveSnapshot_RejectsDuplicateNamesIgnoringCase()
    {
        var directory = CreateTemporaryDirectory();

        try
        {
            var store = new SnapshotStore(directory);
            var user = CreateUser();

            var originalId = store.SaveSnapshot(
                "Test Snapshot",
                CountDefinition,
                TestBitmap,
                "Original snapshot",
                user);

            var exception = Assert.Throws<StorageManagerException>(() =>
                store.SaveSnapshot(
                    "test snapshot",
                    CountDefinition,
                    TestBitmap,
                    "Duplicate snapshot",
                    user));

            Assert.Contains("already exists", exception.Message);

            // The failed insert must leave the original unchanged.
            var original = store.GetSnapshot(originalId);

            Assert.NotNull(original);
            Assert.Equal("Original snapshot", original.Notes);

            using var connection = OpenConnection(directory);
            using var command = connection.CreateCommand();

            command.CommandText = "SELECT COUNT(*) FROM Snapshots;";

            Assert.Equal(1L, (long)command.ExecuteScalar()!);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void GetSnapshot_ReturnsSavedSnapshot()
    {
        var directory = CreateTemporaryDirectory();

        try
        {
            var store = new SnapshotStore(directory);
            var user = CreateUser();

            var id = store.SaveSnapshot(
                "Test Snapshot",
                CountDefinition,
                TestBitmap,
                "A test snapshot",
                user);

            var snapshot = store.GetSnapshot(id);

            Assert.NotNull(snapshot);

            Assert.Equal(id, snapshot.Id);
            Assert.Equal("Test Snapshot", snapshot.Name);
            Assert.Equal(CountDefinition, snapshot.Definition);
            Assert.Equal(TestBitmap, snapshot.Bitmap);
            Assert.Equal("A test snapshot", snapshot.Notes);

            Assert.Equal(user, snapshot.CreatedBy);
            Assert.Equal(user, snapshot.ModifiedBy);

            Assert.Equal(snapshot.CreatedAt, snapshot.ModifiedAt);
            Assert.Equal(DateTimeKind.Utc, snapshot.CreatedAt.Kind);
            Assert.Equal(DateTimeKind.Utc, snapshot.ModifiedAt.Kind);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void GetSnapshot_ReturnsNullWhenNotFound()
    {
        var directory = CreateTemporaryDirectory();

        try
        {
            var store = new SnapshotStore(directory);

            Assert.Null(store.GetSnapshot(Guid.NewGuid()));

            // A lookup should initialise the database lazily.
            Assert.True(File.Exists(
                Path.Combine(directory, "libraries.db")));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Theory]
    [InlineData("<Count>")]
    [InlineData("<selection />")]
    public void SaveSnapshot_InvalidDefinition_DoesNotCreateDatabase(
        string definition)
    {
        var directory = CreateTemporaryDirectory();

        try
        {
            var store = new SnapshotStore(directory);
            var databasePath = Path.Combine(directory, "libraries.db");

            Assert.False(File.Exists(databasePath));

            var exception = Assert.Throws<StorageManagerException>(() =>
                store.SaveSnapshot(
                    "Invalid Snapshot",
                    definition,
                    TestBitmap,
                    null,
                    CreateUser()));

            Assert.Equal(
                "Invalid Snapshot Count XML definition.",
                exception.Message);

            // XML validation must occur before SQLite initialisation.
            Assert.False(File.Exists(databasePath));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void LibrariesAndSnapshots_CanShareDatabase()
    {
        var directory = CreateTemporaryDirectory();

        try
        {
            var user = CreateUser();

            var libraryStore = new LibraryStore(directory);
            var snapshotStore = new SnapshotStore(directory);

            var libraryId = libraryStore.SaveLibrary(
                "Test Library",
                LibraryDefinition,
                null,
                user);

            var snapshotId = snapshotStore.SaveSnapshot(
                "Test Snapshot",
                CountDefinition,
                TestBitmap,
                null,
                user);

            Assert.NotNull(libraryStore.GetLibrary(libraryId));
            Assert.NotNull(snapshotStore.GetSnapshot(snapshotId));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static string CreateTemporaryDirectory()
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            $"PaleyEngine_{Guid.NewGuid():N}");

        Directory.CreateDirectory(directory);

        return directory;
    }

    private static StorageUser CreateUser() =>
        new(Environment.UserName, Environment.UserName);

    private static SqliteConnection OpenConnection(string directory)
    {
        var databasePath = Path.Combine(directory, "libraries.db");

        var connection = new SqliteConnection(
            $"Data Source={databasePath};Pooling=False");

        connection.Open();

        return connection;
    }

    // Deliberately arbitrary bytes: StorageManager must preserve
    // the payload without interpreting or decompressing it.
    private static byte[] TestBitmap =>
        [0x00, 0xFF, 0x12, 0x34, 0x56, 0x78];

    private static string CountDefinition =>
        """
        <Count lev="individuals" ver="1" date="2026-12-26T18:32:53">
          <generator>PaleyEngine.Blazor</generator>
          <database>Test</database>
          <selection>
            <attr id="Occupation band" op="=" lev="" t="179" l="48" color="Blue">
              <value>4</value>
            </attr>
          </selection>
        </Count>
        """;

    private static string LibraryDefinition =>
        """
        <Library ver="1.0">
            <generator>PaleyEngine.Blazor</generator>
            <selection />
        </Library>
        """;
}