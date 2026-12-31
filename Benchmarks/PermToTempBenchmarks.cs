using BenchmarkDotNet.Attributes;
using PaleyEngine.Compression;
using PaleyEngine.StorageManager;
using PaleyEngine.Translations;
using System.IO.MemoryMappedFiles;
using System.Numerics;

namespace PaleyEngine.Benchmarks;

[MemoryDiagnoser]
public class PermToTempBenchmarks
{
    private const string DatabaseDirectory =
        @"C:\Users\jonat\source\repos\FreshCount - Original\DBNEW";

    private const string DataPath =
        DatabaseDirectory + @"\data.dat";

    private const string TranslationPath =
        DatabaseDirectory + @"\PermTemp.dat";

    private const long MaxTempUrn = 53_366_101;

    private const int FileLength = 6_680_000;
    private const int FileSplit = 20_000;
    private const int BitmapLength = 10_000;

    private byte[] _permanentBitmap = null!;

    private BitVector _originalDestination = null!;
    private BitVector _optimisedDestination = null!;
    private BitVector _memoryMappedDestination = null!;
    private BitVector _memoryMappedDirectDestination = null!;

    [Params("Universe", "Divorced")]
    public string SnapshotName { get; set; } = "";

    // ------------------------------------------------------------
    // Setup
    // ------------------------------------------------------------

    [GlobalSetup]
    public void Setup()
    {
        var store = new SnapshotStore(DatabaseDirectory);

        var snapshot = store.ListSnapshots()
            .Single(s => s.Name.Equals(
                SnapshotName,
                StringComparison.OrdinalIgnoreCase));

        var compressedBitmap = store.GetBitmap(snapshot.Id)
            ?? throw new InvalidOperationException(
                $"Snapshot '{SnapshotName}' has no bitmap.");

        // Snapshot bitmaps contain permanent URNs.
        // Decompression is deliberately excluded from timing.
        _permanentBitmap =
            BitmapCompression.Decompress(compressedBitmap);

        _originalDestination = CreateDestination();
        _optimisedDestination = CreateDestination();
        _memoryMappedDestination = CreateDestination();
        _memoryMappedDirectDestination = CreateDestination();

        // Establish the expected translation using the
        // existing engine implementation.
        UrnTranslator.PermToTemp(
            _permanentBitmap,
            TranslationPath,
            MaxTempUrn,
            _originalDestination);

        // Verify optimised enumeration.
        PermToTempOptimised(
            _permanentBitmap,
            TranslationPath,
            MaxTempUrn,
            _optimisedDestination);

        VerifyEqual(
            _originalDestination,
            _optimisedDestination,
            "Optimised");

        // Verify memory-mapped file access.
        PermToTempMemoryMapped(
            _permanentBitmap,
            TranslationPath,
            MaxTempUrn,
            _memoryMappedDestination);

        VerifyEqual(
            _originalDestination,
            _memoryMappedDestination,
            "MemoryMapped");

        // Verify memory mapping with direct bit iteration.
        PermToTempMemoryMappedDirect(
            _permanentBitmap,
            TranslationPath,
            MaxTempUrn,
            _memoryMappedDirectDestination);

        VerifyEqual(
            _originalDestination,
            _memoryMappedDirectDestination,
            "MemoryMappedDirect");

        Console.WriteLine(
            $"Verified all translations for '{SnapshotName}'.");
    }

    private static BitVector CreateDestination()
    {
        return new BitVector(
            DataPath,
            FileLength,
            FileSplit,
            BitmapLength);
    }

    private void VerifyEqual(
        BitVector expected,
        BitVector actual,
        string implementation)
    {
        if (!expected.GetBuffer()
                .AsSpan()
                .SequenceEqual(actual.GetBuffer()))
        {
            throw new InvalidOperationException(
                $"{implementation} translation differs " +
                $"for '{SnapshotName}'.");
        }
    }

    // ------------------------------------------------------------
    // Benchmarks
    // ------------------------------------------------------------

    [Benchmark(Baseline = true)]
    public void Original()
    {
        Array.Clear(_originalDestination.GetBuffer());

        UrnTranslator.PermToTemp(
            _permanentBitmap,
            TranslationPath,
            MaxTempUrn,
            _originalDestination);
    }

    [Benchmark]
    public void Optimised()
    {
        Array.Clear(_optimisedDestination.GetBuffer());

        PermToTempOptimised(
            _permanentBitmap,
            TranslationPath,
            MaxTempUrn,
            _optimisedDestination);
    }

    [Benchmark]
    public void MemoryMapped()
    {
        Array.Clear(_memoryMappedDestination.GetBuffer());

        PermToTempMemoryMapped(
            _permanentBitmap,
            TranslationPath,
            MaxTempUrn,
            _memoryMappedDestination);
    }

    [Benchmark]
    public void MemoryMappedDirect()
    {
        Array.Clear(_memoryMappedDirectDestination.GetBuffer());

        PermToTempMemoryMappedDirect(
            _permanentBitmap,
            TranslationPath,
            MaxTempUrn,
            _memoryMappedDirectDestination);
    }

    // ------------------------------------------------------------
    // Optimised enumeration
    //
    // Original file access, but uses TrailingZeroCount()
    // rather than checking all eight bits in each byte.
    // ------------------------------------------------------------

    private static void PermToTempOptimised(
        byte[] permanentBitmap,
        string translationPath,
        long maxTempUrn,
        BitVector destination)
    {
        ArgumentNullException.ThrowIfNull(permanentBitmap);
        ArgumentException.ThrowIfNullOrWhiteSpace(translationPath);
        ArgumentOutOfRangeException.ThrowIfNegative(maxTempUrn);
        ArgumentNullException.ThrowIfNull(destination);

        var bitmap = destination.GetBuffer();

        if (maxTempUrn / 8 >= bitmap.Length)
        {
            throw new PaleyEngineException(
                "BitVector is too small for MaxTempUrn.");
        }

        using var stream = new FileStream(
            translationPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read);

        using var reader = new BinaryReader(stream);

        foreach (long permanentUrn in
                 EnumerateSetBitsOptimised(permanentBitmap))
        {
            long position = checked(permanentUrn * sizeof(int));

            if (position >= stream.Length)
            {
                continue;
            }

            if (stream.Length - position < sizeof(int))
            {
                throw new PaleyEngineException(
                    $"Incomplete translation entry for permanent URN {permanentUrn}.");
            }

            stream.Seek(position, SeekOrigin.Begin);

            int temporaryUrn = reader.ReadInt32();

            if (temporaryUrn == 0)
            {
                continue;
            }

            if (temporaryUrn < 0 || temporaryUrn > maxTempUrn)
            {
                throw new PaleyEngineException(
                    $"Invalid temporary URN {temporaryUrn} " +
                    $"for permanent URN {permanentUrn}.");
            }

            int byteIndex = temporaryUrn / 8;
            int bitIndex = temporaryUrn % 8;

            if (byteIndex >= bitmap.Length)
            {
                throw new PaleyEngineException(
                    $"Temporary URN {temporaryUrn} exceeds BitVector capacity.");
            }

            bitmap[byteIndex] |= (byte)(1 << bitIndex);
        }
    }

    private static IEnumerable<long> EnumerateSetBitsOptimised(
        byte[] bitmap)
    {
        ArgumentNullException.ThrowIfNull(bitmap);

        for (int byteIndex = 0; byteIndex < bitmap.Length; byteIndex++)
        {
            uint value = bitmap[byteIndex];

            while (value != 0)
            {
                int bit = BitOperations.TrailingZeroCount(value);

                yield return ((long)byteIndex * 8) + bit;

                // Remove the lowest set bit.
                value &= value - 1;
            }
        }
    }

    // ------------------------------------------------------------
    // Memory-mapped translation
    //
    // Uses the original set-bit iterator.
    // Only the file access mechanism changes.
    // ------------------------------------------------------------

    private static void PermToTempMemoryMapped(
        byte[] permanentBitmap,
        string translationPath,
        long maxTempUrn,
        BitVector destination)
    {
        ArgumentNullException.ThrowIfNull(permanentBitmap);
        ArgumentException.ThrowIfNullOrWhiteSpace(translationPath);
        ArgumentOutOfRangeException.ThrowIfNegative(maxTempUrn);
        ArgumentNullException.ThrowIfNull(destination);

        var bitmap = destination.GetBuffer();

        if (maxTempUrn / 8 >= bitmap.Length)
        {
            throw new PaleyEngineException(
                "BitVector is too small for MaxTempUrn.");
        }

        using var mappedFile = MemoryMappedFile.CreateFromFile(
            translationPath,
            FileMode.Open,
            mapName: null,
            capacity: 0,
            MemoryMappedFileAccess.Read);

        using var accessor = mappedFile.CreateViewAccessor(
            0,
            0,
            MemoryMappedFileAccess.Read);

        long fileLength = new FileInfo(translationPath).Length;

        foreach (long permanentUrn in
                 BitVectorOperations.EnumerateSetBits(permanentBitmap))
        {
            long position = checked(permanentUrn * sizeof(int));

            if (position >= fileLength)
            {
                continue;
            }

            if (fileLength - position < sizeof(int))
            {
                throw new PaleyEngineException(
                    $"Incomplete translation entry for permanent URN {permanentUrn}.");
            }

            int temporaryUrn = accessor.ReadInt32(position);

            if (temporaryUrn == 0)
            {
                continue;
            }

            if (temporaryUrn < 0 || temporaryUrn > maxTempUrn)
            {
                throw new PaleyEngineException(
                    $"Invalid temporary URN {temporaryUrn} " +
                    $"for permanent URN {permanentUrn}.");
            }

            int byteIndex = temporaryUrn / 8;
            int bitIndex = temporaryUrn % 8;

            if (byteIndex >= bitmap.Length)
            {
                throw new PaleyEngineException(
                    $"Temporary URN {temporaryUrn} exceeds BitVector capacity.");
            }

            bitmap[byteIndex] |= (byte)(1 << bitIndex);
        }
    }

    // ------------------------------------------------------------
    // Memory-mapped translation with direct bit iteration
    //
    // No IEnumerable, iterator state machine or yield return.
    // Bit scanning happens directly inside the translation loop.
    // ------------------------------------------------------------

    private static void PermToTempMemoryMappedDirect(
        byte[] permanentBitmap,
        string translationPath,
        long maxTempUrn,
        BitVector destination)
    {
        ArgumentNullException.ThrowIfNull(permanentBitmap);
        ArgumentException.ThrowIfNullOrWhiteSpace(translationPath);
        ArgumentOutOfRangeException.ThrowIfNegative(maxTempUrn);
        ArgumentNullException.ThrowIfNull(destination);

        var bitmap = destination.GetBuffer();

        if (maxTempUrn / 8 >= bitmap.Length)
        {
            throw new PaleyEngineException(
                "BitVector is too small for MaxTempUrn.");
        }

        using var mappedFile = MemoryMappedFile.CreateFromFile(
            translationPath,
            FileMode.Open,
            mapName: null,
            capacity: 0,
            MemoryMappedFileAccess.Read);

        using var accessor = mappedFile.CreateViewAccessor(
            0,
            0,
            MemoryMappedFileAccess.Read);

        long fileLength = new FileInfo(translationPath).Length;

        for (int byteIndex = 0;
             byteIndex < permanentBitmap.Length;
             byteIndex++)
        {
            uint value = permanentBitmap[byteIndex];

            while (value != 0)
            {
                int bit = BitOperations.TrailingZeroCount(value);

                long permanentUrn =
                    ((long)byteIndex * 8) + bit;

                // Remove the lowest set bit.
                value &= value - 1;

                long position =
                    checked(permanentUrn * sizeof(int));

                if (position >= fileLength)
                {
                    continue;
                }

                if (fileLength - position < sizeof(int))
                {
                    throw new PaleyEngineException(
                        $"Incomplete translation entry for permanent URN {permanentUrn}.");
                }

                int temporaryUrn = accessor.ReadInt32(position);

                if (temporaryUrn == 0)
                {
                    continue;
                }

                if (temporaryUrn < 0 || temporaryUrn > maxTempUrn)
                {
                    throw new PaleyEngineException(
                        $"Invalid temporary URN {temporaryUrn} " +
                        $"for permanent URN {permanentUrn}.");
                }

                int destinationByte = temporaryUrn / 8;
                int destinationBit = temporaryUrn % 8;

                if (destinationByte >= bitmap.Length)
                {
                    throw new PaleyEngineException(
                        $"Temporary URN {temporaryUrn} exceeds BitVector capacity.");
                }

                bitmap[destinationByte] |=
                    (byte)(1 << destinationBit);
            }
        }
    }
}