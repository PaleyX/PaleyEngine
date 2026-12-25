using System.Xml.Linq;
using PaleyEngine.StorageManager;

namespace RegressionTests;

/// <summary>
/// Integration tests verifying that PaleyEngine stores Libraries
/// alongside the currently opened bitmap database.
/// </summary>
public sealed class LibraryIntegrationTests
{
    [Fact]
    public void SaveLibrary_CreatesStorageAlongsideBitmapDatabase()
    {
        // Resolve Million7 relative to the test assembly.
        // Works on both Windows and Linux.
        var sourceDirectory = Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                "..",
                "..",
                "..",
                "Data",
                "Million7"));

        // Create an isolated directory for this test.
        var testDirectory = Path.Combine(
            Path.GetTempPath(),
            $"PaleyEngine_{Guid.NewGuid():N}");

        Directory.CreateDirectory(testDirectory);

        try
        {
            // Copy only the database metadata files.
            // The bitmap data itself remains in Million7.
            foreach (var filename in new[]
            {
                "info.lki",
                "attributes.lki",
                "values.lki"
            })
            {
                File.Copy(
                    Path.Combine(sourceDirectory, filename),
                    Path.Combine(testDirectory, filename));
            }

            // Update the copied database definition so that
            // bitmap files still resolve to the original directory.
            var infoPath = Path.Combine(
                testDirectory,
                "info.lki");

            var document = XDocument.Load(infoPath);

            foreach (var elementName in new[]
            {
                "DataFile",
                "PermTemp",
                "TempPerm"
            })
            {
                var element = document.Root!.Element(elementName);

                Assert.NotNull(element);

                element.Value = Path.Combine(
                    sourceDirectory,
                    element.Value);
            }

            document.Save(infoPath);

            // Open the copied database through the public engine API.
            var engine = new PaleyEngine.PaleyEngine(infoPath);

            // Library storage should not be created merely
            // by opening the bitmap database.
            var libraryDatabasePath = Path.Combine(
                testDirectory,
                "libraries.db");

            Assert.False(File.Exists(libraryDatabasePath));

            var user = new StorageUser(
                Environment.UserName,
                Environment.UserName);

            const string name = "Integration Test Library";
            const string definition =
                """
                <Library ver="1.0">
                    <generator>PaleyEngine.Blazor</generator>
                    <selection />
                </Library>
                """; const string notes = "Created by regression test";

            // Save through PaleyEngine, not LibraryStore.
            var id = engine.SaveLibrary(
                name,
                definition,
                notes,
                user);

            // Verify that SQLite storage was created in
            // the same directory as the database definition.
            Assert.True(File.Exists(libraryDatabasePath));

            // Retrieve through the public engine API.
            var library = engine.GetLibrary(id);

            Assert.NotNull(library);

            Assert.Equal(id, library.Id);
            Assert.Equal(name, library.Name);
            Assert.Equal(definition, library.Definition);
            Assert.Equal(notes, library.Notes);

            // Verify creator and last-editor attribution.
            Assert.Equal(user, library.CreatedBy);
            Assert.Equal(user, library.ModifiedBy);

            // Verify that the Library also appears in listings.
            var libraries = engine.ListLibraries();

            Assert.Single(libraries);
            Assert.Equal(id, libraries[0].Id);
        }
        finally
        {
            // All SQLite connections are disposed by LibraryStore.
            // The original Million7 database is never modified.
            Directory.Delete(testDirectory, recursive: true);
        }
    }
}