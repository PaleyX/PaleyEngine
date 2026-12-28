using BenchmarkDotNet.Attributes;
using PaleyEngine.Compression;
using LegacyCode;

namespace Benchmarks;

/// <summary>
/// Compares the original OmniCount RLE implementation
/// against the optimised PaleyEngine implementation.
///
/// Both implementations use the same 16-bit RLE format
/// and the same compression block size.
///
/// Correctness and binary compatibility are verified
/// before benchmarking.
///
/// Compression and decompression are measured separately.
/// </summary>
[MemoryDiagnoser]
public class BitmapCompressionBenchmarks
{
    private const int BitmapLength = 1_000_000;

    private byte[] _bitmap = null!;
    private byte[] _compressed = null!;

    [Params("Legacy", "Optimised")]
    public string Algorithm { get; set; } = "";

    [Params(
        "Empty",
        "Full",
        "Sparse",
        "Random",
        "Mixed")]
    public string Pattern { get; set; } = "";

    /// <summary>
    /// Prepares the bitmap and verifies both implementations.
    ///
    /// All correctness checks run outside benchmark timings.
    /// </summary>
    [GlobalSetup]
    public void Setup()
    {
        _bitmap = CreateBitmap(Pattern);

        // Compress using both implementations.
        byte[] legacyCompressed =
            Compression.CompressRunLengthEncoding(_bitmap);

        byte[] optimisedCompressed =
            BitmapCompression.Compress(_bitmap);

        // Both implementations must produce identical bytes.
        if (!legacyCompressed.AsSpan().SequenceEqual(
                optimisedCompressed))
        {
            throw new InvalidOperationException(
                $"Compression parity failed: {Pattern}");
        }

        // Verify both decompressors against both outputs.
        byte[] legacyDecompressed =
            Compression.DecompressRunLengthEncoding(
                optimisedCompressed);

        byte[] optimisedDecompressed =
            BitmapCompression.Decompress(
                legacyCompressed);

        if (!_bitmap.AsSpan().SequenceEqual(
                legacyDecompressed))
        {
            throw new InvalidOperationException(
                $"Legacy decompression failed: {Pattern}");
        }

        if (!_bitmap.AsSpan().SequenceEqual(
                optimisedDecompressed))
        {
            throw new InvalidOperationException(
                $"Optimised decompression failed: {Pattern}");
        }

        // Select the compressed data used by this benchmark.
        _compressed = Algorithm switch
        {
            "Legacy" => legacyCompressed,
            "Optimised" => optimisedCompressed,

            _ => throw new ArgumentOutOfRangeException(
                nameof(Algorithm))
        };

        double ratio =
            (double)_compressed.Length /
            _bitmap.Length * 100;

        Console.WriteLine();
        Console.WriteLine(
            $"Compression: {Algorithm}");

        Console.WriteLine(
            $"Pattern: {Pattern}");

        Console.WriteLine(
            $"Original: {_bitmap.Length:N0} bytes");

        Console.WriteLine(
            $"Compressed: {_compressed.Length:N0} bytes");

        Console.WriteLine(
            $"Size ratio: {ratio:F2}%");

        Console.WriteLine();
    }

    /// <summary>
    /// Measures compression time and allocations.
    /// </summary>
    [Benchmark]
    public byte[] Compress()
    {
        return Algorithm switch
        {
            "Legacy" =>
                Compression.CompressRunLengthEncoding(
                    _bitmap),

            "Optimised" =>
                BitmapCompression.Compress(
                    _bitmap),

            _ => throw new ArgumentOutOfRangeException(
                nameof(Algorithm))
        };
    }

    /// <summary>
    /// Measures decompression time and allocations.
    /// </summary>
    [Benchmark]
    public byte[] Decompress()
    {
        return Algorithm switch
        {
            "Legacy" =>
                Compression.DecompressRunLengthEncoding(
                    _compressed),

            "Optimised" =>
                BitmapCompression.Decompress(
                    _compressed),

            _ => throw new ArgumentOutOfRangeException(
                nameof(Algorithm))
        };
    }

    /// <summary>
    /// Creates representative bitmap data.
    /// All patterns are deterministic.
    /// </summary>
    private static byte[] CreateBitmap(string pattern)
    {
        var bitmap = new byte[BitmapLength];

        var random = new Random(12345);

        switch (pattern)
        {
            case "Empty":
                // All bits clear.
                break;

            case "Full":
                // All bits selected.
                Array.Fill(bitmap, (byte)0xFF);
                break;

            case "Sparse":
                // Approximately one selected bit
                // per 1,000 possible bits.
                for (int i = 0; i < bitmap.Length; i++)
                {
                    if (random.Next(1000) < 8)
                    {
                        bitmap[i] =
                            (byte)(1 << random.Next(8));
                    }
                }
                break;

            case "Random":
                // Randomly distributed bitmap data.
                random.NextBytes(bitmap);
                break;

            case "Mixed":
                // Alternating empty, full and random regions.
                const int regionLength = 10_000;

                for (int offset = 0;
                     offset < bitmap.Length;
                     offset += regionLength)
                {
                    int length = Math.Min(
                        regionLength,
                        bitmap.Length - offset);

                    int region = offset / regionLength;

                    switch (region % 3)
                    {
                        case 0:
                            // Empty region.
                            break;

                        case 1:
                            // Fully selected region.
                            Array.Fill(
                                bitmap,
                                (byte)0xFF,
                                offset,
                                length);
                            break;

                        case 2:
                            // Random region.
                            random.NextBytes(
                                bitmap.AsSpan(offset, length));
                            break;
                    }
                }
                break;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(pattern),
                    pattern,
                    "Unknown bitmap pattern.");
        }

        return bitmap;
    }
}