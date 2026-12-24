using PaleyEngine.Database;

namespace PaleyEngine;

internal sealed class UrnStreamer
{
    private readonly PaleyDatabase _database;

    internal UrnStreamer(PaleyDatabase database)
    {
        _database = database;
    }

    internal IEnumerable<long> GetUrns(QueryResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        using var stream = new FileStream(
            _database.Info.TempPerm,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read);

        using var reader = new BinaryReader(stream);

        long currentPosition = 0;
        long exportedCount = 0;

        foreach (long temporaryUrn in
                 result.BitVector.EnumerateSetBits())
        {
            // Translation entries are Int32 values.
            long requiredPosition =
                temporaryUrn * sizeof(int);

            // Move to the required translation entry.
            if (requiredPosition != currentPosition)
            {
                stream.Seek(
                    requiredPosition,
                    SeekOrigin.Begin);
            }

            // Read the permanent URN.
            long permanentUrn = reader.ReadInt32();

            currentPosition =
                requiredPosition + sizeof(int);

            exportedCount++;

            yield return permanentUrn;
        }

        // Verify that every selected record was exported.
        if (exportedCount != result.SelectionCount)
        {
            throw new PaleyEngineException(
                $"URN export count mismatch. " +
                $"Exported {exportedCount:N0} " +
                $"from {result.SelectionCount:N0} selected records.");
        }
    }
}