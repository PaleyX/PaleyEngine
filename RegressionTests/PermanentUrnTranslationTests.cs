using PaleyEngine;
using PaleyEngine.Schemas;
using PaleyEngine.Translations;
using System.Numerics;
using System.Xml.Linq;

namespace RegressionTests;

/// <summary>
/// Regression tests verifying permanent-URN translation
/// against the real Million7 database.
/// </summary>
public sealed class PermanentUrnTranslationTests(
    DatabaseFixture fixture) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public void Universe_TranslatesToMatchingPermanentUrns()
    {
        // Locate the Million7 database independently of the
        // current working directory, on Windows or Linux.
        var databaseDirectory = Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                "..",
                "..",
                "..",
                "Data",
                "Million7"));

        var infoPath = Path.Combine(
            databaseDirectory,
            "info.lki");

        // Read the original database metadata.
        var info = XmlDataReader.ReadInfo(infoPath);

        // Execute a query selecting the entire universe.
        var document = new XDocument(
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

        var result = fixture.PaleyEngine.Execute(document);

        // Translate selected temporary URNs into a permanent bitmap.
        byte[] permanentBitmap = UrnTranslator.TempToPerm(
            result.BitVector,
            Path.Combine(databaseDirectory, info.TempPerm),
            info.MaxPermUrn);

        // Translation must preserve the selection count.
        long translatedCount = permanentBitmap.Sum(
            value => (long)BitOperations.PopCount(value));

        Assert.Equal(
            result.SelectionCount,
            translatedCount);

        // Access the original temporary bitmap for verification.
        byte[] temporaryBitmap = result.BitVector.GetBuffer();

        // Independently verify the reverse translation.
        using var stream = new FileStream(
            Path.Combine(databaseDirectory, info.PermTemp),
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read);

        using var reader = new BinaryReader(stream);

        long verifiedCount = 0;

        for (long permanentUrn = 0;
             permanentUrn <= info.MaxPermUrn;
             permanentUrn++)
        {
            int permanentByte = (int)(permanentUrn / 8);
            int permanentBit = (int)(permanentUrn % 8);

            // Skip permanent URNs outside the selection.
            if ((permanentBitmap[permanentByte] &
                 (1 << permanentBit)) == 0)
            {
                continue;
            }

            // Reverse-map this permanent URN to its temporary URN.
            stream.Seek(
                permanentUrn * sizeof(int),
                SeekOrigin.Begin);

            int temporaryUrn = reader.ReadInt32();

            Assert.InRange(
                temporaryUrn,
                0,
                temporaryBitmap.Length * 8 - 1);

            int temporaryByte = temporaryUrn / 8;
            int temporaryBit = temporaryUrn % 8;

            // Verify the original query selected that temporary URN.
            Assert.True(
                (temporaryBitmap[temporaryByte] &
                 (1 << temporaryBit)) != 0,
                $"Permanent URN {permanentUrn} maps to " +
                $"unselected temporary URN {temporaryUrn}.");

            verifiedCount++;
        }

        // Every translated permanent URN must have been verified.
        Assert.Equal(
            result.SelectionCount,
            verifiedCount);

        // A universe query must include the highest permanent URN
        // declared in info.lki.
        long maxPermUrn = info.MaxPermUrn;

        int maxByte = (int)(maxPermUrn / 8);
        int maxBit = (int)(maxPermUrn % 8);

        Assert.True(
            (permanentBitmap[maxByte] & (1 << maxBit)) != 0,
            $"Maximum permanent URN {maxPermUrn} " +
            "was not selected by the universe query.");
    }

    /// <summary>
    /// Verifies that translating a real query selection from
    /// temporary URNs to permanent URNs and back again preserves
    /// exactly the original selection.
    ///
    /// This exercises both translation directions using the
    /// actual Million7 translation files.
    /// </summary>
    [Fact]
    public void Universe_TempToPermToTemp_PreservesSelection()
    {
        // Locate the Million7 database.
        var databaseDirectory = Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                "..",
                "..",
                "..",
                "Data",
                "Million7"));

        var infoPath = Path.Combine(
            databaseDirectory,
            "info.lki");

        var info = XmlDataReader.ReadInfo(infoPath);

        // Execute a query selecting the entire universe.
        var document = new XDocument(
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

        var result = fixture.PaleyEngine.Execute(document);

        // Translate the temporary selection into permanent URNs.
        var permanentBitmap = UrnTranslator.TempToPerm(
            result.BitVector,
            Path.Combine(databaseDirectory, info.TempPerm),
            info.MaxPermUrn);

        // Create a fresh BitVector using the database's dimensions.
        // This matches the representation used by query execution.
        var restoredVector = new BitVector(
            Path.Combine(databaseDirectory, info.DataFile),
            info.FileLength,
            info.FileSplit,
            info.BitmapLength);

        // Translate directly into the destination BitVector.
        // No intermediate temporary bitmap or array copy is required.
        UrnTranslator.PermToTemp(
            permanentBitmap,
            Path.Combine(databaseDirectory, info.PermTemp),
            info.MaxTempUrn,
            restoredVector);

        // Enumerate the original temporary URNs.
        var originalUrns =
            result.BitVector.EnumerateSetBits().ToArray();

        // Enumerate the restored temporary URNs.
        var restoredUrns =
            restoredVector.EnumerateSetBits().ToArray();

        // Every temporary URN must survive the round trip.
        Assert.Equal(originalUrns, restoredUrns);

        // The number of selected records must also be preserved.
        Assert.Equal(result.SelectionCount, restoredUrns.LongLength);
    }
}