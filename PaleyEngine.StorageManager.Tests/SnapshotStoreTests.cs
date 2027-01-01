using Microsoft.Data.Sqlite;

namespace PaleyEngine.StorageManager.Tests;

public sealed class SnapshotStoreTests
{
    private const long TestCount = 7141;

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
                TestCount,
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
                    Count,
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
            Assert.Equal(TestCount, reader.GetInt64(1));
            Assert.Equal(CountDefinition, reader.GetString(2));
            Assert.Equal(TestBitmap, reader.GetFieldValue<byte[]>(3));
            Assert.Equal("A test snapshot", reader.GetString(4));

            // A new Snapshot has identical creation and modification times.
            Assert.Equal(reader.GetString(5), reader.GetString(6));

            // Verify creator and last-editor attribution.
            Assert.Equal(user.Id, reader.GetString(7));
            Assert.Equal(user.DisplayName, reader.GetString(8));
            Assert.Equal(user.Id, reader.GetString(9));
            Assert.Equal(user.DisplayName, reader.GetString(10));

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
                TestCount,
                CountDefinition,
                TestBitmap,
                "Original snapshot",
                user);

            // SQLite must reject a name differing only by case.
            var exception = Assert.Throws<StorageManagerException>(() =>
                store.SaveSnapshot(
                    "test snapshot",
                    TestCount,
                    CountDefinition,
                    TestBitmap,
                    "Duplicate snapshot",
                    user));

            Assert.Contains("already exists", exception.Message);

            // The failed insert must preserve the original bitmap.
            var originalBitmap = store.GetBitmap(originalId);

            Assert.NotNull(originalBitmap);
            Assert.Equal(TestBitmap, originalBitmap);

            using var connection = OpenConnection(directory);
            using var command = connection.CreateCommand();

            command.CommandText = "SELECT COUNT(*) FROM Snapshots;";

            // No additional row should have been inserted.
            Assert.Equal(1L, (long)command.ExecuteScalar()!);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void GetSnapshotInfo_ReturnsDefinitionAndMetadata()
    {
        var directory = CreateTemporaryDirectory();

        try
        {
            var store = new SnapshotStore(directory);
            var user = CreateUser();

            var id = store.SaveSnapshot(
                "Test Snapshot",
                TestCount,
                CountDefinition,
                TestBitmap,
                "A test snapshot",
                user);

            // Retrieve the definition and metadata.
            var snapshot = store.GetSnapshotInfo(id);

            Assert.NotNull(snapshot);

            Assert.Equal(id, snapshot.Id);
            Assert.Equal("Test Snapshot", snapshot.Name);
            Assert.Equal(CountDefinition, snapshot.Definition);
            Assert.Equal("A test snapshot", snapshot.Notes);
            // The historical count must match the persisted value.
            Assert.Equal(TestCount, snapshot.Count);

            // Verify creation and modification metadata.
            Assert.Equal(user, snapshot.CreatedBy);
            Assert.Equal(user, snapshot.ModifiedBy);

            Assert.Equal(
                snapshot.CreatedAt,
                snapshot.ModifiedAt);

            Assert.Equal(DateTimeKind.Utc, snapshot.CreatedAt.Kind);
            Assert.Equal(DateTimeKind.Utc, snapshot.ModifiedAt.Kind);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void GetSnapshotInfo_ReturnsNullWhenNotFound()
    {
        var directory = CreateTemporaryDirectory();

        try
        {
            var store = new SnapshotStore(directory);

            // A missing Snapshot is a normal lookup result.
            var snapshot = store.GetSnapshotInfo(Guid.NewGuid());

            Assert.Null(snapshot);

            // Lookup should initialise the database automatically.
            Assert.True(File.Exists(
                Path.Combine(directory, "libraries.db")));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void GetBitmap_ReturnsSavedBitmap()
    {
        var directory = CreateTemporaryDirectory();

        try
        {
            var store = new SnapshotStore(directory);
            var user = CreateUser();

            // Save an opaque bitmap payload.
            var id = store.SaveSnapshot(
                "Test Snapshot",
                TestCount,
                CountDefinition,
                TestBitmap,
                "A test snapshot",
                user);

            // Retrieve only the compressed bitmap.
            var bitmap = store.GetBitmap(id);

            Assert.NotNull(bitmap);

            // StorageManager must preserve the bytes exactly.
            Assert.Equal(TestBitmap, bitmap);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void GetBitmap_ReturnsNullWhenNotFound()
    {
        var directory = CreateTemporaryDirectory();

        try
        {
            var store = new SnapshotStore(directory);

            // A missing Snapshot must return null.
            Assert.Null(store.GetBitmap(Guid.NewGuid()));

            // Lookup should initialise the database lazily.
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

            // Invalid Count XML must be rejected before persistence.
            var exception = Assert.Throws<StorageManagerException>(() =>
                store.SaveSnapshot(
                    "Invalid Snapshot",
                    TestCount,
                    definition,
                    TestBitmap,
                    null,
                    CreateUser()));

            Assert.Equal(
                "Invalid Snapshot Count XML definition.",
                exception.Message);

            // XML validation must happen before SQLite initialisation.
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

            // Save a Library and a Snapshot to the same SQLite database.
            var libraryId = libraryStore.SaveLibrary(
                "Test Library",
                LibraryDefinition,
                null,
                user);

            var snapshotId = snapshotStore.SaveSnapshot(
                "Test Snapshot",
                TestCount,
                CountDefinition,
                TestBitmap,
                null,
                user);

            // Verify both stores can retrieve their respective data.
            Assert.NotNull(libraryStore.GetLibrary(libraryId));

            Assert.Equal(
                TestBitmap,
                snapshotStore.GetBitmap(snapshotId));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void ListSnapshots_ReturnsSnapshotsInAlphabeticalOrder()
    {
        var directory = CreateTemporaryDirectory();

        try
        {
            var store = new SnapshotStore(directory);
            var user = CreateUser();

            // Save Snapshots in deliberately unsorted order.
            var zebraId = store.SaveSnapshot(
                "Zebra",
                TestCount,
                CountDefinition,
                TestBitmap,
                "Zebra notes",
                user);

            var appleId = store.SaveSnapshot(
                "apple",
                TestCount,
                CountDefinition,
                TestBitmap,
                "Apple notes",
                user);

            var mangoId = store.SaveSnapshot(
                "Mango",
                TestCount,
                CountDefinition,
                TestBitmap,
                null,
                user);

            // Retrieve lightweight Snapshot summaries.
            var snapshots = store.ListSnapshots();

            Assert.Equal(3, snapshots.Count);

            // Verify case-insensitive alphabetical ordering.
            Assert.Equal("apple", snapshots[0].Name);
            Assert.Equal("Mango", snapshots[1].Name);
            Assert.Equal("Zebra", snapshots[2].Name);

            // Verify the correct GUIDs remain associated with each name.
            Assert.Equal(appleId, snapshots[0].Id);
            Assert.Equal(mangoId, snapshots[1].Id);
            Assert.Equal(zebraId, snapshots[2].Id);

            // Verify modification metadata is preserved.
            foreach (var snapshot in snapshots)
            {
                Assert.Equal(user, snapshot.ModifiedBy);

                Assert.Equal(
                    DateTimeKind.Utc,
                    snapshot.ModifiedAt.Kind);
            }
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void ListSnapshots_ReturnsEmptyListWhenNoSnapshotsExist()
    {
        var directory = CreateTemporaryDirectory();

        try
        {
            var store = new SnapshotStore(directory);

            // Listing should initialise the database automatically.
            var snapshots = store.ListSnapshots();

            Assert.NotNull(snapshots);
            Assert.Empty(snapshots);

            Assert.True(File.Exists(
                Path.Combine(directory, "libraries.db")));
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