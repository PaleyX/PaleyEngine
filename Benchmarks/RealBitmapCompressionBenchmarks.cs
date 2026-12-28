using System.Xml.Linq;
using BenchmarkDotNet.Attributes;
using LegacyCode;
using PaleyEngine.Compression;
using PaleyEngine.Schemas;
using PaleyEngine.Translations;

namespace Benchmarks;

/// <summary>
/// Benchmarks the original OmniCount RLE implementation
/// against the optimised PaleyEngine implementation.
///
/// Uses real query results generated from saved Libraries.
///
/// Query execution, URN translation and correctness checks
/// are excluded from benchmark timings.
/// </summary>
[MemoryDiagnoser]
public class RealBitmapCompressionBenchmarks
{
    private byte[] _bitmap = null!;
    private byte[] _compressed = null!;

    private const string DatabaseEnvironmentVariable =
        "PALEYENGINE_BENCHMARK_DATABASE";

    /// <summary>
    /// Compression implementation being benchmarked.
    /// </summary>
    [Params("Legacy", "Optimised")]
    public string Algorithm { get; set; } = "";

    /// <summary>
    /// Each saved Library becomes a benchmark parameter.
    /// GUIDs are used because Library names can change.
    /// </summary>
    [ParamsSource(nameof(Libraries))]
    public Guid LibraryId { get; set; }

    /// <summary>
    /// Discovers the Libraries belonging to the configured
    /// bitmap database.
    /// </summary>
    public IEnumerable<Guid> Libraries
    {
        get
        {
            var databasePath = GetDatabasePath();

            var engine = new PaleyEngine.PaleyEngine(
                databasePath);

            return engine.ListLibraries()
                .Select(library => library.Id)
                .ToArray();
        }
    }

    /// <summary>
    /// Executes the selected Library, translates the result
    /// to permanent URNs and verifies compression parity.
    ///
    /// All preparation and verification is excluded
    /// from benchmark timings.
    /// </summary>
    [GlobalSetup]
    public void Setup()
    {
        var databasePath = GetDatabasePath();

        var engine = new PaleyEngine.PaleyEngine(
            databasePath);

        var library = engine.ListLibraries()
            .Single(library => library.Id == LibraryId);

        // Construct a Count containing only a Library reference.
        var query = new XDocument(
            new XElement(
                "Count",
                new XAttribute("lev", "individuals"),
                new XAttribute("ver", "1"),
                new XAttribute("date", "benchmark"),
                new XElement(
                    "generator",
                    "PaleyEngine.Benchmarks"),
                new XElement(
                    "database",
                    "Benchmark"),
                new XElement(
                    "selection",
                    new XElement(
                        "library",
                        new XAttribute("id", library.Id),
                        new XAttribute("name", library.Name),
                        new XAttribute("l", 0),
                        new XAttribute("t", 0)))));

        // Execute the saved Library logic.
        var result = engine.Execute(query);

        // Read the database metadata.
        var info = XmlDataReader.ReadInfo(databasePath);

        var databaseDirectory =
            Path.GetDirectoryName(databasePath)!;

        var translationPath = Path.Combine(
            databaseDirectory,
            info.TempPerm);

        // Translate temporary URNs into a permanent-URN bitmap.
        _bitmap = UrnTranslator.TempToPerm(
            result.BitVector,
            translationPath,
            info.MaxPermUrn);

        // Compress using both implementations.
        byte[] legacyCompressed =
            Compression.CompressRunLengthEncoding(_bitmap);

        byte[] optimisedCompressed =
            BitmapCompression.Compress(_bitmap);

        // Verify byte-for-byte compression parity.
        if (!legacyCompressed.AsSpan().SequenceEqual(
                optimisedCompressed))
        {
            throw new InvalidOperationException(
                $"Compression parity failed: {library.Name}");
        }

        // Cross-check decompression compatibility.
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
                $"Legacy decompression failed: {library.Name}");
        }

        if (!_bitmap.AsSpan().SequenceEqual(
                optimisedDecompressed))
        {
            throw new InvalidOperationException(
                $"Optimised decompression failed: {library.Name}");
        }

        // Select the compressed data used by this benchmark.
        _compressed = Algorithm switch
        {
            "Legacy" => legacyCompressed,
            "Optimised" => optimisedCompressed,

            _ => throw new ArgumentOutOfRangeException(
                nameof(Algorithm))
        };

        // Report the real selection and compressed size.
        double ratio = _bitmap.Length == 0
            ? 0
            : 100.0 * _compressed.Length / _bitmap.Length;

        Console.WriteLine();
        Console.WriteLine($"Library: {library.Name}");
        Console.WriteLine($"Algorithm: {Algorithm}");
        Console.WriteLine(
            $"Selection: {result.SelectionCount:N0}");
        Console.WriteLine(
            $"Universe: {result.UniverseCount:N0}");
        Console.WriteLine(
            $"Bitmap: {_bitmap.Length:N0} bytes");
        Console.WriteLine(
            $"Compressed: {_compressed.Length:N0} bytes");
        Console.WriteLine($"Ratio: {ratio:F2}%");
        Console.WriteLine();
    }

    /// <summary>
    /// Measures compression time and memory allocations.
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
    /// Measures decompression time and memory allocations.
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
    /// Retrieves the configured database path.
    /// No database location is hard-coded into the benchmark.
    /// </summary>
    private static string GetDatabasePath()
    {
        var path = Environment.GetEnvironmentVariable(
            DatabaseEnvironmentVariable);

        if (string.IsNullOrWhiteSpace(path))
        {
            throw new InvalidOperationException(
                $"Set {DatabaseEnvironmentVariable} " +
                "to the full path of info.lki.");
        }

        path = Path.GetFullPath(path);

        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                "Benchmark database not found.",
                path);
        }

        return path;
    }
}