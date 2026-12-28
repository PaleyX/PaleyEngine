using PaleyEngine;
using PaleyEngine.Compression;
using PaleyEngine.StorageManager;
using System.Numerics;

namespace RegressionTests;

/// <summary>
/// Regression tests verifying that saved Snapshots preserve
/// the permanent URNs selected by an executed query.
///
/// Each test uses isolated SQLite storage while reading
/// the original Million7 bitmap and translation files.
/// </summary>
public sealed class SnapshotTests
{
    [Fact]
    public void SaveSnapshot_PreservesPermanentUrns()
    {
        // Create an isolated database for this test.
        using var fixture = new IsolatedDatabaseFixture();

        var engine = fixture.Engine;

        // Execute a query selecting the entire universe.
        var query = Tools.CreateDocument(
            Tools.Attr("UNIVERSE", "EVERYBODY"));

        var result = engine.Execute(query);

        // Obtain the expected permanent URNs through the
        // engine's existing URN streaming implementation.
        var expectedUrns = engine.GetUrns(result)
            .Order()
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
        var store = new SnapshotStore(
            fixture.DatabaseDirectory);

        var compressedBitmap = store.GetBitmap(snapshotId);

        Assert.NotNull(compressedBitmap);

        // Decompress the saved permanent-URN bitmap.
        var permanentBitmap =
            BitmapCompression.Decompress(compressedBitmap);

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
}