using PaleyEngine;
using PaleyEngine.Compression;
using PaleyEngine.StorageManager;
using System.Numerics;
using System.Xml.Linq;

namespace RegressionTests;

/// <summary>
/// Regression tests verifying that saved Snapshots preserve
/// the permanent URNs selected by an executed query.
///
/// Each test uses isolated SQLite storage while reading the
/// original Million7 bitmap and translation files.
/// </summary>
public sealed class SnapshotTests
{
    [Fact]
    public void SaveSnapshot_PreservesPermanentUrns()
    {
        // Locate the original Million7 regression database.
        var sourceDirectory = Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                "..",
                "..",
                "..",
                "Data",
                "Million7"));

        // Create an isolated directory for Snapshot storage.
        var testDirectory = Path.Combine(
            Path.GetTempPath(),
            $"PaleyEngine_SnapshotRegression_{Guid.NewGuid():N}");

        Directory.CreateDirectory(testDirectory);

        try
        {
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
                    Path.Combine(testDirectory, filename));
            }

            var infoPath = Path.Combine(
                testDirectory,
                "info.lki");

            // Point the isolated database definition at the
            // original read-only bitmap and translation files.
            var infoDocument = XDocument.Load(infoPath);

            foreach (var elementName in new[]
            {
                "DataFile",
                "PermTemp",
                "TempPerm"
            })
            {
                var element = infoDocument.Root!
                    .Element(elementName)
                    ?? throw new InvalidOperationException(
                        $"Missing database information: {elementName}");

                element.Value = Path.Combine(
                    sourceDirectory,
                    element.Value);
            }

            infoDocument.Save(infoPath);

            // Open the isolated database.
            var engine = new PaleyEngine.PaleyEngine(infoPath);

            // Execute a query selecting the entire universe.
            var query = new XDocument(
                new XElement(
                    "Count",
                    new XAttribute("lev", "individuals"),
                    new XAttribute("ver", "1"),
                    new XAttribute("date", "x"),
                    new XElement("generator", "RegressionTests"),
                    new XElement("database", "Million7"),
                    new XElement(
                        "selection",
                        new XElement(
                            "attr",
                            new XAttribute("id", "UNIVERSE"),
                            new XAttribute("op", "="),
                            new XAttribute("lev", ""),
                            new XAttribute("l", "0"),
                            new XAttribute("t", "0"),
                            new XElement("value", "EVERYBODY")))));

            var result = engine.Execute(query);

            // Obtain the expected permanent URNs through the
            // engine's existing URN streaming implementation.
            var expectedUrns = engine.GetUrns(result)
                .OrderBy(urn => urn)
                .ToArray();

            // Save the executed selection as a Snapshot.
            var user = new StorageUser(
                Environment.UserName,
                Environment.UserName);

            var snapshotId = engine.SaveSnapshot(
                "Universe Snapshot",
                query.ToString(),
                "Snapshot regression test",
                result,
                user);

            Assert.NotEqual(Guid.Empty, snapshotId);

            // Retrieve the compressed bitmap directly from
            // the isolated SQLite database.
            var store = new SnapshotStore(testDirectory);

            var compressedBitmap = store.GetBitmap(snapshotId);

            Assert.NotNull(compressedBitmap);

            // Decompress the saved permanent-URN bitmap.
            var permanentBitmap =
                BitmapCompressor.Decompress(compressedBitmap);

            // Verify that translation preserved the selection count.
            long actualCount = permanentBitmap.Sum(
                value => (long)BitOperations.PopCount(value));

            Assert.Equal(result.SelectionCount, actualCount);

            // Enumerate permanent URNs directly from the bitmap.
            var actualUrns =
                BitVectorOperations.EnumerateSetBits(permanentBitmap)
                    .ToArray();

            // Every saved permanent URN must match the original
            // query's permanent-URN selection, in ascending order.
            Assert.Equal(expectedUrns, actualUrns);
        }
        finally
        {
            // Remove only the isolated test directory.
            // The original Million7 database remains untouched.
            Directory.Delete(testDirectory, recursive: true);
        }
    }
}