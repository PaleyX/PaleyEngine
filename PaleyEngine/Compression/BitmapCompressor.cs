using System.Buffers;
using System.Buffers.Binary;

namespace PaleyEngine.Compression;

/// <summary>
/// Compresses and decompresses permanent-URN bitmaps using
/// the original OmniCount 16-bit run-length encoding format.
///
/// Compression uses a pooled buffer to minimise allocations.
/// Decompression reads directly from the compressed byte array
/// and uses Span operations to expand runs efficiently.
///
/// The original OmniCount implementations are preserved in
/// the legacy project for parity testing.
/// </summary>
internal static class BitmapCompressor
{
    // Original OmniCount compression block size:
    // 5,000 UInt16 words = 10,000 bytes.
    internal const int BlockLength = 5000;

    /// <summary>
    /// Compresses a permanent-URN bitmap.
    /// </summary>
    internal static byte[] Compress(byte[] bitmap)
    {
        return CompressRunLengthEncoding(bitmap);
    }

    /// <summary>
    /// Decompresses a previously compressed permanent-URN bitmap.
    /// </summary>
    internal static byte[] Decompress(byte[] compressed)
    {
        return DecompressRunLengthEncoding(compressed);
    }

    // =========================================================
    // RLE Compression
    // =========================================================

    /// <summary>
    /// Compresses bitmap data using the original 16-bit RLE format.
    ///
    /// Runs of zero and UInt16.MaxValue are encoded as a marker
    /// followed by a run length.
    ///
    /// Blocks are stored uncompressed when RLE offers no reduction.
    ///
    /// Uses a pooled encoding buffer to avoid per-block allocations.
    /// </summary>
    private static byte[] CompressRunLengthEncoding(byte[] bitmap)
    {
        ArgumentNullException.ThrowIfNull(bitmap);

        if (bitmap.Length % sizeof(ushort) != 0)
        {
            throw new ArgumentException(
                "Bitmap length must be divisible by two.",
                nameof(bitmap));
        }

        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);

        // Store the original uncompressed byte length.
        writer.Write(bitmap.Length);

        int totalWords = bitmap.Length / sizeof(ushort);

        // Determine the number of 5,000-word blocks.
        int blockCount =
            (totalWords + BlockLength - 1) / BlockLength;

        writer.Write(blockCount);

        // Worst case: every word becomes a marker and run length.
        const int maxEncodedWords = BlockLength * 2;

        ushort[] encodedBuffer =
            ArrayPool<ushort>.Shared.Rent(maxEncodedWords);

        try
        {
            int wordOffset = 0;

            for (int block = 0; block < blockCount; block++)
            {
                int wordsInBlock = Math.Min(
                    BlockLength,
                    totalWords - wordOffset);

                ReadOnlySpan<byte> source = bitmap.AsSpan(
                    wordOffset * sizeof(ushort),
                    wordsInBlock * sizeof(ushort));

                int encodedCount = 0;

                // Encode directly from the bitmap bytes.
                for (int i = 0; i < wordsInBlock;)
                {
                    ushort value =
                        BinaryPrimitives.ReadUInt16LittleEndian(
                            source.Slice(i * sizeof(ushort)));

                    if (value == 0 ||
                        value == ushort.MaxValue)
                    {
                        int runLength = 0;

                        while (i < wordsInBlock &&
                               runLength < ushort.MaxValue)
                        {
                            ushort next =
                                BinaryPrimitives.ReadUInt16LittleEndian(
                                    source.Slice(
                                        i * sizeof(ushort)));

                            if (next != value)
                            {
                                break;
                            }

                            runLength++;
                            i++;
                        }

                        encodedBuffer[encodedCount++] = value;

                        encodedBuffer[encodedCount++] =
                            (ushort)runLength;
                    }
                    else
                    {
                        encodedBuffer[encodedCount++] = value;
                        i++;
                    }
                }

                // Use RLE only when it produces fewer words.
                bool useCompressed =
                    encodedCount < wordsInBlock;

                writer.Write(wordsInBlock);

                writer.Write(
                    useCompressed
                        ? encodedCount
                        : wordsInBlock);

                if (useCompressed)
                {
                    for (int i = 0; i < encodedCount; i++)
                    {
                        writer.Write(encodedBuffer[i]);
                    }
                }
                else
                {
                    // Preserve the original uncompressed bytes.
                    writer.Write(source);
                }

                wordOffset += wordsInBlock;
            }

            writer.Flush();

            return stream.ToArray();
        }
        finally
        {
            ArrayPool<ushort>.Shared.Return(
                encodedBuffer,
                clearArray: false);
        }
    }

    // =========================================================
    // RLE Decompression
    // =========================================================

    /// <summary>
    /// Decompresses the original 16-bit RLE format directly
    /// from the compressed byte array.
    ///
    /// Eliminates MemoryStream and BinaryReader overhead.
    ///
    /// Uses BinaryPrimitives for little-endian reads,
    /// Span.Clear/Fill for runs and Span.CopyTo for raw blocks.
    ///
    /// Validates headers, block lengths, run lengths and
    /// the total amount of compressed and decompressed data.
    /// </summary>
    private static byte[] DecompressRunLengthEncoding(
        byte[] compressed)
    {
        ArgumentNullException.ThrowIfNull(compressed);

        ReadOnlySpan<byte> source = compressed;

        int inputOffset = 0;

        int originalLength =
            ReadInt32(source, ref inputOffset);

        int blockCount =
            ReadInt32(source, ref inputOffset);

        if (originalLength < 0 ||
            originalLength % sizeof(ushort) != 0 ||
            blockCount < 0)
        {
            throw new PaleyEngineException(
                "Invalid compressed bitmap header.");
        }

        var bitmap = new byte[originalLength];

        int outputOffset = 0;

        for (int block = 0; block < blockCount; block++)
        {
            int uncompressedWords =
                ReadInt32(source, ref inputOffset);

            int storedWords =
                ReadInt32(source, ref inputOffset);

            if (uncompressedWords < 0 ||
                uncompressedWords > BlockLength ||
                storedWords < 0 ||
                storedWords > BlockLength ||
                (long)outputOffset +
                    uncompressedWords * sizeof(ushort) >
                    bitmap.Length)
            {
                throw new PaleyEngineException(
                    "Invalid compressed bitmap block.");
            }

            if (storedWords == uncompressedWords)
            {
                // Copy an uncompressed block directly.
                int byteCount =
                    storedWords * sizeof(ushort);

                if (inputOffset > source.Length - byteCount)
                {
                    throw new PaleyEngineException(
                        "Unexpected end of compressed bitmap.");
                }

                source.Slice(inputOffset, byteCount).CopyTo(
                    bitmap.AsSpan(outputOffset, byteCount));

                inputOffset += byteCount;
                outputOffset += byteCount;

                continue;
            }

            int wordsDecoded = 0;

            for (int i = 0; i < storedWords;)
            {
                ushort word =
                    ReadUInt16(source, ref inputOffset);

                i++;

                if (word == 0 ||
                    word == ushort.MaxValue)
                {
                    if (i >= storedWords)
                    {
                        throw new PaleyEngineException(
                            "Missing RLE run length.");
                    }

                    ushort runLength =
                        ReadUInt16(source, ref inputOffset);

                    i++;

                    if (runLength == 0 ||
                        wordsDecoded + runLength >
                            uncompressedWords)
                    {
                        throw new PaleyEngineException(
                            "Invalid RLE run length.");
                    }

                    int byteCount =
                        runLength * sizeof(ushort);

                    Span<byte> destination =
                        bitmap.AsSpan(
                            outputOffset,
                            byteCount);

                    if (word == 0)
                    {
                        destination.Clear();
                    }
                    else
                    {
                        destination.Fill(0xFF);
                    }

                    outputOffset += byteCount;
                    wordsDecoded += runLength;
                }
                else
                {
                    if (wordsDecoded >= uncompressedWords)
                    {
                        throw new PaleyEngineException(
                            "RLE block exceeds expected length.");
                    }

                    BinaryPrimitives.WriteUInt16LittleEndian(
                        bitmap.AsSpan(
                            outputOffset,
                            sizeof(ushort)),
                        word);

                    outputOffset += sizeof(ushort);
                    wordsDecoded++;
                }
            }

            if (wordsDecoded != uncompressedWords)
            {
                throw new PaleyEngineException(
                    "RLE block length mismatch.");
            }
        }

        if (outputOffset != originalLength ||
            inputOffset != source.Length)
        {
            throw new PaleyEngineException(
                "Compressed bitmap length mismatch.");
        }

        return bitmap;
    }

    // =========================================================
    // Direct Input Helpers
    // =========================================================

    /// <summary>
    /// Reads a little-endian Int32 directly from a byte span.
    /// Validates that sufficient input remains.
    /// </summary>
    private static int ReadInt32(
        ReadOnlySpan<byte> source,
        ref int offset)
    {
        if (offset > source.Length - sizeof(int))
        {
            throw new PaleyEngineException(
                "Unexpected end of compressed bitmap.");
        }

        int value = BinaryPrimitives.ReadInt32LittleEndian(
            source.Slice(offset, sizeof(int)));

        offset += sizeof(int);

        return value;
    }

    /// <summary>
    /// Reads a little-endian UInt16 directly from a byte span.
    /// Validates that sufficient input remains.
    /// </summary>
    private static ushort ReadUInt16(
        ReadOnlySpan<byte> source,
        ref int offset)
    {
        if (offset > source.Length - sizeof(ushort))
        {
            throw new PaleyEngineException(
                "Unexpected end of compressed bitmap.");
        }

        ushort value = BinaryPrimitives.ReadUInt16LittleEndian(
            source.Slice(offset, sizeof(ushort)));

        offset += sizeof(ushort);

        return value;
    }
}