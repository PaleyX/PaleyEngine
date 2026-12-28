using System.Xml.Linq;

namespace RegressionTests;

/// <summary>
/// Creates an isolated Million7 database for regression tests
/// that write Libraries or Snapshots.
///
/// Database metadata is copied into a temporary directory.
/// Bitmap and translation files remain in the original
/// Million7 directory and are accessed read-only.
///
/// Each fixture owns its SQLite storage and deletes it
/// when disposed.
/// </summary>
internal sealed class IsolatedDatabaseFixture : IDisposable
{
    private readonly string _testDirectory;

    public PaleyEngine.PaleyEngine Engine { get; }

    public string DatabaseDirectory => _testDirectory;

    public IsolatedDatabaseFixture()
    {
        // Locate the checked-in Million7 database.
        var sourceDirectory = Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                "..",
                "..",
                "..",
                "Data",
                "Million7"));

        // Create an isolated directory for this test.
        _testDirectory = Path.Combine(
            Path.GetTempPath(),
            $"PaleyEngine_Isolated_{Guid.NewGuid():N}");

        Directory.CreateDirectory(_testDirectory);

        // Copy the database metadata files.
        foreach (var filename in new[]
        {
            "info.lki",
            "attributes.lki",
            "values.lki"
        })
        {
            File.Copy(
                Path.Combine(sourceDirectory, filename),
                Path.Combine(_testDirectory, filename));
        }

        var infoPath = Path.Combine(
            _testDirectory,
            "info.lki");

        // Redirect bitmap and translation references to
        // the original read-only Million7 files.
        var document = XDocument.Load(infoPath);

        foreach (var elementName in new[]
        {
            "DataFile",
            "PermTemp",
            "TempPerm"
        })
        {
            var element = document.Root!
                .Element(elementName)
                ?? throw new InvalidOperationException(
                    $"Missing database information: {elementName}");

            element.Value = Path.Combine(
                sourceDirectory,
                element.Value);
        }

        document.Save(infoPath);

        // The engine uses the isolated metadata directory,
        // so its LibraryStore and SnapshotStore write there.
        Engine = new PaleyEngine.PaleyEngine(infoPath);
    }

    public void Dispose()
    {
        if (Directory.Exists(_testDirectory))
        {
            Directory.Delete(
                _testDirectory,
                recursive: true);
        }
    }
}