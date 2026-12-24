using Microsoft.Data.Sqlite;

namespace PaleyEngine.StorageManager.Tests;

public class LibraryStoreTests
{
    [Fact]
    public void Initialise_CreatesDatabaseAndLibrariesTable()
    {
        // Create a unique temporary directory for this test.
        var directory = Path.Combine(
            Path.GetTempPath(),
            $"PaleyEngine_{Guid.NewGuid():N}");

        Directory.CreateDirectory(directory);

        try
        {
            var store = new LibraryStore(directory);

            // Initialise the SQLite database.
            store.Initialise();

            var databasePath = Path.Combine(
                directory,
                "libraries.db");

            Assert.True(File.Exists(databasePath));

            // Keep SQLite resources inside a separate scope so
            // they are disposed before the directory is deleted.
            {
                using var connection = new SqliteConnection(
                    $"Data Source={databasePath};Pooling=False");

                connection.Open();

                using var command = connection.CreateCommand();

                // Verify that the Libraries table exists.
                command.CommandText =
                    """
                    SELECT COUNT(*)
                    FROM sqlite_master
                    WHERE type = 'table'
                      AND name = 'Libraries';
                    """;

                var count = Convert.ToInt32(
                    command.ExecuteScalar());

                Assert.Equal(1, count);
            }
        }
        finally
        {
            // All SQLite connections have been disposed.
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void SaveLibrary_InsertsLibraryIntoDatabase()
    {
        // Create an isolated database for this test.
        var directory = Path.Combine(
            Path.GetTempPath(),
            $"PaleyEngine_{Guid.NewGuid():N}");

        Directory.CreateDirectory(directory);

        try
        {
            var store = new LibraryStore(directory);

            // Identify the user creating the library.
            var user = new StorageUser(
                Environment.UserName,
                Environment.UserName);

            const string libraryName = "Test Library";
            const string notes = "A test library";

            // Save the library. This should also initialise
            // the database automatically if it does not exist.
            var id = store.SaveLibrary(
                libraryName,
                LibraryDefinition,
                notes,
                user);

            // A new library must receive a valid GUID.
            Assert.NotEqual(Guid.Empty, id);

            var databasePath = Path.Combine(
                directory,
                "libraries.db");

            // Verify lazy database creation.
            Assert.True(File.Exists(databasePath));

            // Ensure the connection, command and reader are
            // disposed before temporary directory cleanup.
            {
                using var connection = new SqliteConnection(
                    $"Data Source={databasePath};Pooling=False");

                connection.Open();

                using var command = connection.CreateCommand();

                // Retrieve the saved library, including
                // creator and last-editor attribution.
                command.CommandText =
                    """
                    SELECT
                        Id,
                        Name,
                        Definition,
                        Notes,
                        CreatedAt,
                        ModifiedAt,
                        CreatedBy,
                        CreatedByName,
                        ModifiedBy,
                        ModifiedByName
                    FROM Libraries
                    WHERE Id = $id;
                    """;

                command.Parameters.AddWithValue(
                    "$id", id.ToString());

                using var reader = command.ExecuteReader();

                // The saved library must exist.
                Assert.True(reader.Read());

                // Verify the library's identity and content.
                Assert.Equal(
                    id.ToString(),
                    reader.GetString(0));

                Assert.Equal(
                    libraryName,
                    reader.GetString(1));

                Assert.Equal(
                    LibraryDefinition,
                    reader.GetString(2));

                Assert.Equal(
                    notes,
                    reader.GetString(3));

                // Creation and modification timestamps
                // must initially be identical.
                Assert.Equal(
                    reader.GetString(4),
                    reader.GetString(5));

                // Verify creator attribution.
                Assert.Equal(
                    user.Id,
                    reader.GetString(6));

                Assert.Equal(
                    user.DisplayName,
                    reader.GetString(7));

                // A newly created library has the same
                // creator and last editor.
                Assert.Equal(
                    user.Id,
                    reader.GetString(8));

                Assert.Equal(
                    user.DisplayName,
                    reader.GetString(9));

                // There should be exactly one matching row.
                Assert.False(reader.Read());
            }
        }
        finally
        {
            // SQLite resources have been released.
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void SaveLibrary_RejectsDuplicateNamesIgnoringCase()
    {
        // Create an isolated temporary database.
        var directory = Path.Combine(
            Path.GetTempPath(),
            $"PaleyEngine_{Guid.NewGuid():N}");

        Directory.CreateDirectory(directory);

        try
        {
            var store = new LibraryStore(directory);

            var user = new StorageUser(
                Environment.UserName,
                Environment.UserName);

            // Save the original library.
            var originalId = store.SaveLibrary(
                "Test Library",
                LibraryDefinition,
                "Original library",
                user);

            Assert.NotEqual(Guid.Empty, originalId);

            // Attempt to save another library with the same
            // name but different capitalisation.
            // SQLite should reject this because Name has
            // a UNIQUE constraint with COLLATE NOCASE.
            var exception = Assert.Throws<StorageManagerException>(() =>
                store.SaveLibrary(
                    "test library",
                    LibraryDefinition,
                    "Duplicate library",
                    user));

            Assert.Contains("already exists", exception.Message);

            // Verify that the failed insert did not alter
            // the original library or create another row.
            var databasePath = Path.Combine(
                directory,
                "libraries.db");

            {
                using var connection = new SqliteConnection(
                    $"Data Source={databasePath};Pooling=False");

                connection.Open();

                using var command = connection.CreateCommand();

                command.CommandText =
                    """
                SELECT Id, Notes
                FROM Libraries
                WHERE Name = $name;
                """;

                command.Parameters.AddWithValue(
                    "$name", "Test Library");

                using var reader = command.ExecuteReader();

                Assert.True(reader.Read());

                Assert.Equal(
                    originalId.ToString(),
                    reader.GetString(0));

                Assert.Equal(
                    "Original library",
                    reader.GetString(1));

                // No second matching row should exist.
                Assert.False(reader.Read());
            }
        }
        finally
        {
            // Connections are disposed before cleanup.
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void GetLibrary_ReturnsSavedLibrary()
    {
        // Create an isolated temporary database.
        var directory = Path.Combine(
            Path.GetTempPath(),
            $"PaleyEngine_{Guid.NewGuid():N}");

        Directory.CreateDirectory(directory);

        try
        {
            var store = new LibraryStore(directory);

            var user = new StorageUser(
                Environment.UserName,
                Environment.UserName);

            const string name = "Test Library";
            const string notes = "A test library";

            // Save a library and retrieve it by its GUID.
            var id = store.SaveLibrary(
                name,
                LibraryDefinition,
                notes,
                user);

            var library = store.GetLibrary(id);

            // Verify that the library was found.
            Assert.NotNull(library);

            // Verify its identity and saved content.
            Assert.Equal(id, library.Id);
            Assert.Equal(name, library.Name);
            Assert.Equal(LibraryDefinition, library.Definition);
            Assert.Equal(notes, library.Notes);

            // Verify creator attribution.
            Assert.Equal(user, library.CreatedBy);

            // A newly saved library has the same last editor.
            Assert.Equal(user, library.ModifiedBy);

            // Creation and modification timestamps must match.
            Assert.Equal(library.CreatedAt, library.ModifiedAt);

            // Timestamps must retain their UTC designation.
            Assert.Equal(DateTimeKind.Utc, library.CreatedAt.Kind);
            Assert.Equal(DateTimeKind.Utc, library.ModifiedAt.Kind);
        }
        finally
        {
            // GetLibrary disposes its SQLite resources internally.
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void GetLibrary_ReturnsNullWhenNotFound()
    {
        // Create an isolated temporary directory.
        var directory = Path.Combine(
            Path.GetTempPath(),
            $"PaleyEngine_{Guid.NewGuid():N}");

        Directory.CreateDirectory(directory);

        try
        {
            var store = new LibraryStore(directory);

            // Attempt to retrieve a library that does not exist.
            // GetLibrary should initialise the database automatically.
            var library = store.GetLibrary(Guid.NewGuid());

            // Missing libraries are represented by null.
            Assert.Null(library);

            // Verify that lazy initialisation occurred.
            var databasePath = Path.Combine(
                directory,
                "libraries.db");

            Assert.True(File.Exists(databasePath));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void ListLibraries_ReturnsLibrariesInAlphabeticalOrder()
    {
        // Create an isolated temporary database.
        var directory = Path.Combine(
            Path.GetTempPath(),
            $"PaleyEngine_{Guid.NewGuid():N}");

        Directory.CreateDirectory(directory);

        try
        {
            var store = new LibraryStore(directory);

            var user = new StorageUser(
                Environment.UserName,
                Environment.UserName);

            // Save libraries in deliberately unsorted order.
            var zebraId = store.SaveLibrary(
                "Zebra",
                LibraryDefinition,
                "Zebra notes",
                user);

            var appleId = store.SaveLibrary(
                "apple",
                LibraryDefinition,
                "Apple notes",
                user);

            var mangoId = store.SaveLibrary(
                "Mango",
                LibraryDefinition,
                null,
                user);

            // Retrieve all libraries.
            var libraries = store.ListLibraries();

            // Verify that all three libraries were returned.
            Assert.Equal(3, libraries.Count);

            // Verify case-insensitive alphabetical ordering.
            Assert.Equal("apple", libraries[0].Name);
            Assert.Equal("Mango", libraries[1].Name);
            Assert.Equal("Zebra", libraries[2].Name);

            // Verify that the correct IDs were retained.
            Assert.Equal(appleId, libraries[0].Id);
            Assert.Equal(mangoId, libraries[1].Id);
            Assert.Equal(zebraId, libraries[2].Id);

            // Verify that complete library data was retrieved.
            Assert.Equal(
                LibraryDefinition,
                libraries[0].Definition);

            Assert.Equal(
                "Apple notes",
                libraries[0].Notes);

            // Verify that nullable notes are handled correctly.
            Assert.Null(libraries[1].Notes);

            // Verify creator and last-editor attribution.
            foreach (var library in libraries)
            {
                Assert.Equal(user, library.CreatedBy);
                Assert.Equal(user, library.ModifiedBy);

                // Newly created libraries have matching timestamps.
                Assert.Equal(
                    library.CreatedAt,
                    library.ModifiedAt);

                // Timestamps must retain their UTC designation.
                Assert.Equal(
                    DateTimeKind.Utc,
                    library.CreatedAt.Kind);

                Assert.Equal(
                    DateTimeKind.Utc,
                    library.ModifiedAt.Kind);
            }
        }
        finally
        {
            // LibraryStore disposes its SQLite connections internally.
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void ListLibraries_ReturnsEmptyListWhenNoLibrariesExist()
    {
        // Create an isolated temporary directory.
        var directory = Path.Combine(
            Path.GetTempPath(),
            $"PaleyEngine_{Guid.NewGuid():N}");

        Directory.CreateDirectory(directory);

        try
        {
            var store = new LibraryStore(directory);

            // Listing libraries should initialise the database
            // automatically, even when nothing has been saved.
            var libraries = store.ListLibraries();

            // An empty database must return an empty collection.
            Assert.NotNull(libraries);
            Assert.Empty(libraries);

            // Verify that lazy initialisation created the database.
            var databasePath = Path.Combine(
                directory,
                "libraries.db");

            Assert.True(File.Exists(databasePath));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Theory]
    [InlineData("<Library>")]
    [InlineData("<selection />")]
    public void SaveLibrary_InvalidDefinition_DoesNotCreateDatabase(
        string definition)
    {
        // Create an isolated temporary directory.
        var directory = Path.Combine(
            Path.GetTempPath(),
            $"PaleyEngine_{Guid.NewGuid():N}");

        Directory.CreateDirectory(directory);

        try
        {
            var store = new LibraryStore(directory);

            var user = new StorageUser(
                Environment.UserName,
                Environment.UserName);

            var databasePath = Path.Combine(
                directory,
                "libraries.db");

            // The database must not exist before saving.
            Assert.False(File.Exists(databasePath));

            // Invalid XML must be rejected at the storage boundary.
            var exception = Assert.Throws<StorageManagerException>(() =>
                store.SaveLibrary(
                    "Invalid Library",
                    definition,
                    null,
                    user));

            Assert.Equal(
                "Invalid Library XML definition.",
                exception.Message);

            // Validation must happen before Initialise().
            // No SQLite database should have been created.
            Assert.False(File.Exists(databasePath));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static string LibraryDefinition =>
        """
        <Library ver="1.0">
            <generator>PaleyEngine.Blazor</generator>
            <selection />
        </Library>
        """;
}