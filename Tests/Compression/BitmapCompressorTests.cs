using LegacyCode;
using PaleyEngine;
using PaleyEngine.Compression;

namespace Tests.Compression;

/// <summary>
/// Regression tests for the production RLE compressor.
///
/// Verifies:
/// - The original OmniCount binary format.
/// - Round-trip correctness.
/// - Byte-for-byte parity with the legacy implementation.
/// - Cross-compatibility between legacy and production.
/// - Rejection of malformed compressed data.
/// </summary>
public sealed class BitmapCompressorTests
{
    // =========================================================
    // Compression format
    // =========================================================

    [Fact]
    public void Compress_AllZeros_ProducesSmallerOutput()
    {
        // 10,000 bytes = one complete compression block.
        var bitmap = new byte[10_000];

        byte[] compressed = BitmapCompression.Compress(bitmap);

        // Header: original length + block count.
        // Block: uncompressed count + compressed count.
        // Data: zero marker + run length.
        Assert.Equal(20, compressed.Length);

        using var stream = new MemoryStream(compressed);
        using var reader = new BinaryReader(stream);

        Assert.Equal(10_000, reader.ReadInt32());
        Assert.Equal(1, reader.ReadInt32());

        Assert.Equal(5_000, reader.ReadInt32());
        Assert.Equal(2, reader.ReadInt32());

        Assert.Equal((ushort)0, reader.ReadUInt16());
        Assert.Equal((ushort)5_000, reader.ReadUInt16());
    }

    [Fact]
    public void Compress_MixedData_StoresUncompressedWhenSmaller()
    {
        // Four non-special UInt16 words.
        byte[] bitmap =
        [
            1, 0,
            2, 0,
            3, 0,
            4, 0
        ];

        byte[] compressed = BitmapCompression.Compress(bitmap);

        using var stream = new MemoryStream(compressed);
        using var reader = new BinaryReader(stream);

        Assert.Equal(8, reader.ReadInt32());
        Assert.Equal(1, reader.ReadInt32());

        // Compression would not reduce this block.
        Assert.Equal(4, reader.ReadInt32());
        Assert.Equal(4, reader.ReadInt32());

        Assert.Equal((ushort)1, reader.ReadUInt16());
        Assert.Equal((ushort)2, reader.ReadUInt16());
        Assert.Equal((ushort)3, reader.ReadUInt16());
        Assert.Equal((ushort)4, reader.ReadUInt16());
    }

    [Fact]
    public void Compress_MultipleBlocks_PreservesBlockBoundaries()
    {
        // 10,002 bytes = 5,001 UInt16 words.
        // This requires two compression blocks.
        var bitmap = new byte[10_002];

        byte[] compressed = BitmapCompression.Compress(bitmap);

        using var stream = new MemoryStream(compressed);
        using var reader = new BinaryReader(stream);

        Assert.Equal(10_002, reader.ReadInt32());
        Assert.Equal(2, reader.ReadInt32());

        // First block: 5,000 zero words, compressed.
        Assert.Equal(5_000, reader.ReadInt32());
        Assert.Equal(2, reader.ReadInt32());

        Assert.Equal((ushort)0, reader.ReadUInt16());
        Assert.Equal((ushort)5_000, reader.ReadUInt16());

        // Second block: one zero word.
        // RLE would take two words, so store uncompressed.
        Assert.Equal(1, reader.ReadInt32());
        Assert.Equal(1, reader.ReadInt32());

        Assert.Equal((ushort)0, reader.ReadUInt16());

        Assert.Equal(stream.Length, stream.Position);
    }

    // =========================================================
    // Round-trip correctness
    // =========================================================

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(10_000)]
    [InlineData(10_002)]
    [InlineData(100_000)]
    [InlineData(1_000_000)]
    public void CompressDecompress_RoundTripPreservesBitmap(
        int length)
    {
        byte[] bitmap = CreateBitmap(length, 12345);

        byte[] compressed = BitmapCompression.Compress(bitmap);
        byte[] decompressed = BitmapCompression.Decompress(compressed);

        Assert.Equal(bitmap, decompressed);
    }

    // =========================================================
    // Legacy parity
    // =========================================================

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(10_000)]
    [InlineData(10_002)]
    [InlineData(100_000)]
    [InlineData(1_000_000)]
    public void Compress_MatchesLegacyByteForByte(int length)
    {
        byte[] bitmap = CreateBitmap(length, 54321);

        byte[] legacyCompressed =
            LegacyCode.Compression.CompressRunLengthEncoding(bitmap);

        byte[] optimisedCompressed =
            BitmapCompression.Compress(bitmap);

        Assert.Equal(legacyCompressed, optimisedCompressed);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(10_000)]
    [InlineData(10_002)]
    [InlineData(100_000)]
    [InlineData(1_000_000)]
    public void Decompress_IsCompatibleWithLegacy(int length)
    {
        byte[] bitmap = CreateBitmap(length, 67890);

        byte[] legacyCompressed =
            LegacyCode.Compression.CompressRunLengthEncoding(bitmap);

        byte[] optimisedCompressed =
            BitmapCompression.Compress(bitmap);

        // Production reads legacy output.
        byte[] productionResult =
            BitmapCompression.Decompress(legacyCompressed);

        // Legacy reads production output.
        byte[] legacyResult =
            LegacyCode.Compression.DecompressRunLengthEncoding(
                optimisedCompressed);

        Assert.Equal(bitmap, productionResult);
        Assert.Equal(bitmap, legacyResult);
        Assert.Equal(productionResult, legacyResult);
    }

    // =========================================================
    // Invalid input
    // =========================================================

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    public void Decompress_TruncatedHeader_Throws(int length)
    {
        byte[] compressed = new byte[length];

        Assert.Throws<PaleyEngineException>(() =>
            BitmapCompression.Decompress(compressed));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(3, 0)]
    [InlineData(0, -1)]
    public void Decompress_InvalidHeader_Throws(
        int originalLength,
        int blockCount)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);

        writer.Write(originalLength);
        writer.Write(blockCount);

        Assert.Throws<PaleyEngineException>(() =>
            BitmapCompression.Decompress(stream.ToArray()));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(5001, 0)]
    [InlineData(1, -1)]
    [InlineData(1, 5001)]
    [InlineData(2, 1)]
    public void Decompress_InvalidBlock_Throws(
        int uncompressedWords,
        int storedWords)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);

        writer.Write(2);
        writer.Write(1);

        writer.Write(uncompressedWords);
        writer.Write(storedWords);

        Assert.Throws<PaleyEngineException>(() =>
            BitmapCompression.Decompress(stream.ToArray()));
    }

    [Fact]
    public void Decompress_MissingRunLength_Throws()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);

        writer.Write(4);
        writer.Write(1);

        writer.Write(2);
        writer.Write(1);

        writer.Write((ushort)0);

        Assert.Throws<PaleyEngineException>(() =>
            BitmapCompression.Decompress(stream.ToArray()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void Decompress_InvalidRunLength_Throws(
        ushort runLength)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);

        writer.Write(6);
        writer.Write(1);

        writer.Write(3);
        writer.Write(2);

        writer.Write((ushort)0);
        writer.Write(runLength);

        Assert.Throws<PaleyEngineException>(() =>
            BitmapCompression.Decompress(stream.ToArray()));
    }

    [Fact]
    public void Decompress_TruncatedUncompressedBlock_Throws()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);

        writer.Write(4);
        writer.Write(1);

        writer.Write(2);
        writer.Write(2);

        writer.Write((ushort)1234);

        Assert.Throws<PaleyEngineException>(() =>
            BitmapCompression.Decompress(stream.ToArray()));
    }

    [Fact]
    public void Decompress_UnexpectedTrailingData_Throws()
    {
        byte[] bitmap = new byte[10_000];

        byte[] compressed = BitmapCompression.Compress(bitmap);

        byte[] corrupted = new byte[compressed.Length + 1];

        Array.Copy(compressed, corrupted, compressed.Length);
        corrupted[^1] = 0xFF;

        Assert.Throws<PaleyEngineException>(() =>
            BitmapCompression.Decompress(corrupted));
    }

    [Fact]
    public void Decompress_BlockCountMismatch_Throws()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);

        writer.Write(4);
        writer.Write(0);

        Assert.Throws<PaleyEngineException>(() =>
            BitmapCompression.Decompress(stream.ToArray()));
    }

    // =========================================================
    // Test data
    // =========================================================

    /// <summary>
    /// Creates deterministic bitmap data containing:
    /// - Long zero runs.
    /// - Long all-one runs.
    /// - Random literal data.
    /// - Partial blocks where applicable.
    /// </summary>
    private static byte[] CreateBitmap(int length, int seed)
    {
        var bitmap = new byte[length];

        var random = new Random(seed);
        random.NextBytes(bitmap);

        if (length >= 10_000)
        {
            Array.Fill(bitmap, (byte)0, 0, 2_000);
            Array.Fill(bitmap, (byte)0xFF, 2_000, 2_000);
        }

        return bitmap;
    }
}