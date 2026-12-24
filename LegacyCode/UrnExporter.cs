using PaleyEngine;
using PaleyEngine.Database;
using PaleyEngine.Translations;

namespace LegacyCode;

internal sealed class UrnExporter
{
    private readonly PaleyDatabase _database;

    internal UrnExporter(PaleyDatabase database)
    {
        _database = database;
    }

    internal IEnumerable<long> GetUrns(QueryResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        using TemporaryFile tempSource = new();
        using TemporaryFile tempObject = new();

        result.BitVector.DumpVector(tempSource.Pathname);

        var length = new FileInfo(_database.Info.PermTemp).Length;

        UrnTranslator.BinaryTempToPerm(
            tempSource.Pathname,
            tempObject.Pathname,
            _database.Info.TempPerm,
            length);

        foreach (var urn in EnumerateUrns(tempObject.Pathname, result.SelectionCount))
        {
            yield return urn;
        }
    }

    private static IEnumerable<long> EnumerateUrns(string dumpedPath, long expected)
    {
        var currentTally = 0;

        using var stream = new FileStream(
            dumpedPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.None);

        using var reader = new BinaryReader(stream);

        const int toRead = 2048;

        var urn = 0;

        for (; ; )
        {
            var buffer = reader.ReadBytes(toRead);

            foreach (var t in buffer)
            {
                var b = t;
                var bit = 0;

                while (b > 0)
                {
                    if ((b & 1) != 0)
                    {
                        currentTally++;

                        yield return urn + bit;
                    }

                    b >>= 1;
                    bit++;
                }

                urn += 8;
            }

            if (buffer.Length < toRead)
            {
                break;
            }
        }

        if (currentTally != expected)
        {
            throw new PaleyEngineException(
                $"Export didn't export all URNs. " +
                $"Exported {currentTally:N0} from {expected:N0}");
        }
    }
}