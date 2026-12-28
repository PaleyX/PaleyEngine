namespace RegressionTests;

/// <summary>
/// Regression tests verifying that saved Snapshots behave
/// identically to live Attribute selections in Boolean queries.
///
/// Each test uses an isolated Million7 database so that
/// Snapshot persistence cannot modify the original database.
/// </summary>
public sealed class SnapshotQueryTests
{
    [Fact]
    public void SnapshotAndSnapshot_MatchesLiveAttributeQuery()
    {
        // Create an isolated Million7 database with its own
        // SQLite storage for saved Snapshots.
        using var fixture = new IsolatedDatabaseFixture();

        var engine = fixture.Engine;

        // Create two Snapshots from real Million7 selections.
        var newspaperId = Tools.SaveSnapshot(
            engine,
            "Newspaper Snapshot",
            Tools.Attr("Newspaper", "2", "3", "4"));

        var townId = Tools.SaveSnapshot(
            engine,
            "Town Snapshot",
            Tools.Attr("Town", "Bradford", "Leeds"));

        // Execute the equivalent live-Attribute AND query.
        var liveQuery = Tools.CreateDocument(
            Tools.And(
                Tools.Attr("Newspaper", "2", "3", "4"),
                Tools.Attr("Town", "Bradford", "Leeds")));

        var liveResult = engine.Execute(liveQuery);

        // Execute the same AND operation using saved Snapshots.
        var snapshotQuery = Tools.CreateDocument(
            Tools.And(
                Tools.Snapshot(newspaperId, "Newspaper Snapshot"),
                Tools.Snapshot(townId, "Town Snapshot")));

        var snapshotResult = engine.Execute(snapshotQuery);

        // Verify the known-good Million7 selection count.
        Assert.Equal(7141, liveResult.SelectionCount);

        // The Snapshot query must select the same number of records.
        Assert.Equal(
            liveResult.SelectionCount,
            snapshotResult.SelectionCount);

        // Compare the actual permanent URNs, not merely counts.
        var expectedUrns = engine.GetUrns(liveResult)
            .Order()
            .ToArray();

        var actualUrns = engine.GetUrns(snapshotResult)
            .Order()
            .ToArray();

        Assert.Equal(expectedUrns, actualUrns);
    }

    [Fact]
    public void SnapshotOrSnapshot_MatchesLiveAttributeQuery()
    {
        using var fixture = new IsolatedDatabaseFixture();

        var engine = fixture.Engine;

        // Create two Snapshots from real Million7 selections.
        var newspaperId = Tools.SaveSnapshot(
            engine,
            "Newspaper Snapshot",
            Tools.Attr("Newspaper", "2", "3", "4"));

        var townId = Tools.SaveSnapshot(
            engine,
            "Town Snapshot",
            Tools.Attr("Town", "Bradford", "Leeds"));

        // Execute the equivalent live-Attribute OR query.
        var liveQuery = Tools.CreateDocument(
            Tools.Or(
                Tools.Attr("Newspaper", "2", "3", "4"),
                Tools.Attr("Town", "Bradford", "Leeds")));

        var liveResult = engine.Execute(liveQuery);

        // Execute the same OR operation using saved Snapshots.
        var snapshotQuery = Tools.CreateDocument(
            Tools.Or(
                Tools.Snapshot(newspaperId, "Newspaper Snapshot"),
                Tools.Snapshot(townId, "Town Snapshot")));

        var snapshotResult = engine.Execute(snapshotQuery);

        // Both queries must select exactly the same records.
        Assert.Equal(
            liveResult.SelectionCount,
            snapshotResult.SelectionCount);

        var expectedUrns = engine.GetUrns(liveResult)
            .Order()
            .ToArray();

        var actualUrns = engine.GetUrns(snapshotResult)
            .Order()
            .ToArray();

        Assert.Equal(expectedUrns, actualUrns);
    }

    [Fact]
    public void SnapshotNot_MatchesLiveAttributeQuery()
    {
        // Use isolated SQLite storage for this test.
        using var fixture = new IsolatedDatabaseFixture();

        var engine = fixture.Engine;

        // Save a Snapshot of Newspaper = 2, 3 or 4.
        var newspaperId = Tools.SaveSnapshot(
            engine,
            "Newspaper Snapshot",
            Tools.Attr("Newspaper", "2", "3", "4"));

        // Execute the live Attribute query with NOT.
        var liveQuery = Tools.CreateDocument(
            Tools.Not(
                Tools.Attr("Newspaper", "2", "3", "4")));

        var liveResult = engine.Execute(liveQuery);

        // Execute the equivalent query using the saved Snapshot.
        var snapshotQuery = Tools.CreateDocument(
            Tools.Not(
                Tools.Snapshot(newspaperId, "Newspaper Snapshot")));

        var snapshotResult = engine.Execute(snapshotQuery);

        // Both queries must select the same number of records.
        Assert.Equal(
            liveResult.SelectionCount,
            snapshotResult.SelectionCount);

        // Compare the actual permanent URNs.
        var expectedUrns = engine.GetUrns(liveResult)
            .Order()
            .ToArray();

        var actualUrns = engine.GetUrns(snapshotResult)
            .Order()
            .ToArray();

        Assert.Equal(expectedUrns, actualUrns);
    }

    /// <summary>
    /// Verifies that multiple Snapshot references can participate
    /// in nested Boolean logic and produce exactly the same
    /// selection as the equivalent live Attribute query.
    /// </summary>
    [Fact]
    public void NestedSnapshotLogic_MatchesLiveAttributeQuery()
    {
        // Each test uses its own isolated Million7 SQLite storage.
        using var fixture = new IsolatedDatabaseFixture();

        var engine = fixture.Engine;

        // Create three Snapshots from independent selections.
        var newspaperId = Tools.SaveSnapshot(
            engine,
            "Newspaper Snapshot",
            Tools.Attr("Newspaper", "2", "3", "4"));

        var townId = Tools.SaveSnapshot(
            engine,
            "Town Snapshot",
            Tools.Attr("Town", "Bradford", "Leeds"));

        var postcodeId = Tools.SaveSnapshot(
            engine,
            "Postcode Snapshot",
            Tools.Attr("Postcode area", "HP", "SA"));

        // Execute the equivalent live Attribute expression:
        //
        // (Newspaper OR Town) AND NOT(Postcode)
        var liveQuery = Tools.CreateDocument(
            Tools.And(
                Tools.Or(
                    Tools.Attr("Newspaper", "2", "3", "4"),
                    Tools.Attr("Town", "Bradford", "Leeds")),
                Tools.Not(
                    Tools.Attr("Postcode area", "HP", "SA"))));

        var liveResult = engine.Execute(liveQuery);

        // Execute the same nested expression using Snapshots.
        var snapshotQuery = Tools.CreateDocument(
            Tools.And(
                Tools.Or(
                    Tools.Snapshot(newspaperId, "Newspaper Snapshot"),
                    Tools.Snapshot(townId, "Town Snapshot")),
                Tools.Not(
                    Tools.Snapshot(postcodeId, "Postcode Snapshot"))));

        var snapshotResult = engine.Execute(snapshotQuery);

        // Verify selection counts agree.
        Assert.Equal(
            liveResult.SelectionCount,
            snapshotResult.SelectionCount);

        // Verify every selected permanent URN agrees.
        var expectedUrns = engine.GetUrns(liveResult)
            .Order()
            .ToArray();

        var actualUrns = engine.GetUrns(snapshotResult)
            .Order()
            .ToArray();

        Assert.Equal(expectedUrns, actualUrns);
    }
}