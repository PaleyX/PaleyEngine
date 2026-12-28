using PaleyEngine;
using System;
using System.Collections.Generic;
using System.Text;

namespace LegacyCode;

internal class Compression
{
    // =========================================================
    // Original Run-Length Encoding
    // =========================================================

    /// <summary>
    /// Original 16-bit RLE compression implementation.
    ///
    /// Runs of zero and UInt16.MaxValue are encoded as
    /// a marker followed by a run length.
    ///
    /// Blocks are stored uncompressed when RLE is not smaller.
    /// </summary>
    internal static byte[] CompressRunLengthEncoding(byte[] bitmap)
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

        writer.Write(bitmap.Length);

        int totalWords = bitmap.Length / sizeof(ushort);

        int blockCount =
            (totalWords + PaleyEngine.Compression.BitmapCompression.BlockLength - 1) / PaleyEngine.Compression.BitmapCompression.BlockLength;

        writer.Write(blockCount);

        int wordOffset = 0;

        for (int block = 0; block < blockCount; block++)
        {
            int wordsInBlock = Math.Min(
                PaleyEngine.Compression.BitmapCompression.BlockLength,
                totalWords - wordOffset);

            var source = new ushort[wordsInBlock];

            for (int i = 0; i < wordsInBlock; i++)
            {
                int byteOffset =
                    (wordOffset + i) * sizeof(ushort);

                source[i] = (ushort)(
                    bitmap[byteOffset] |
                    (bitmap[byteOffset + 1] << 8));
            }

            var encoded = new List<ushort>();

            for (int i = 0; i < source.Length;)
            {
                ushort value = source[i];

                if (value == 0 || value == ushort.MaxValue)
                {
                    int runLength = 0;

                    while (i < source.Length &&
                           source[i] == value &&
                           runLength < ushort.MaxValue)
                    {
                        runLength++;
                        i++;
                    }

                    encoded.Add(value);
                    encoded.Add((ushort)runLength);
                }
                else
                {
                    encoded.Add(value);
                    i++;
                }
            }

            bool useCompressed =
                encoded.Count < source.Length;

            writer.Write(wordsInBlock);

            writer.Write(
                useCompressed
                    ? encoded.Count
                    : source.Length);

            IEnumerable<ushort> output =
                useCompressed
                    ? encoded
                    : source;

            foreach (ushort word in output)
            {
                writer.Write(word);
            }

            wordOffset += wordsInBlock;
        }

        writer.Flush();

        return stream.ToArray();
    }

    /// <summary>
    /// Original 16-bit RLE decompression implementation.
    ///
    /// Validates block lengths and run counts.
    /// </summary>
    internal static byte[] DecompressRunLengthEncoding(
        byte[] compressed)
    {
        ArgumentNullException.ThrowIfNull(compressed);

        using var stream = new MemoryStream(compressed);
        using var reader = new BinaryReader(stream);

        try
        {
            int originalLength = reader.ReadInt32();
            int blockCount = reader.ReadInt32();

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
                int uncompressedWords = reader.ReadInt32();
                int storedWords = reader.ReadInt32();

                if (uncompressedWords < 0 ||
                    uncompressedWords > PaleyEngine.Compression.BitmapCompression.BlockLength ||
                    storedWords < 0 ||
                    storedWords > PaleyEngine.Compression.BitmapCompression.BlockLength ||
                    (long)outputOffset +
                        uncompressedWords * sizeof(ushort) >
                        bitmap.Length)
                {
                    throw new PaleyEngineException(
                        "Invalid compressed bitmap block.");
                }

                if (storedWords == uncompressedWords)
                {
                    int bytesToRead =
                        storedWords * sizeof(ushort);

                    int bytesRead = reader.Read(
                        bitmap,
                        outputOffset,
                        bytesToRead);

                    if (bytesRead != bytesToRead)
                    {
                        throw new PaleyEngineException(
                            "Unexpected end of compressed bitmap.");
                    }

                    outputOffset += bytesToRead;
                    continue;
                }

                int wordsDecoded = 0;

                for (int i = 0; i < storedWords;)
                {
                    ushort word = reader.ReadUInt16();
                    i++;

                    if (word == 0 || word == ushort.MaxValue)
                    {
                        if (i >= storedWords)
                        {
                            throw new PaleyEngineException(
                                "Missing RLE run length.");
                        }

                        ushort runLength = reader.ReadUInt16();
                        i++;

                        if (runLength == 0 ||
                            wordsDecoded + runLength >
                                uncompressedWords)
                        {
                            throw new PaleyEngineException(
                                "Invalid RLE run length.");
                        }

                        for (int j = 0; j < runLength; j++)
                        {
                            bitmap[outputOffset++] =
                                (byte)word;

                            bitmap[outputOffset++] =
                                (byte)(word >> 8);
                        }

                        wordsDecoded += runLength;
                    }
                    else
                    {
                        if (wordsDecoded >= uncompressedWords)
                        {
                            throw new PaleyEngineException(
                                "RLE block exceeds expected length.");
                        }

                        bitmap[outputOffset++] =
                            (byte)word;

                        bitmap[outputOffset++] =
                            (byte)(word >> 8);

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
                stream.Position != stream.Length)
            {
                throw new PaleyEngineException(
                    "Compressed bitmap length mismatch.");
            }

            return bitmap;
        }
        catch (EndOfStreamException ex)
        {
            throw new PaleyEngineException(
                "Unexpected end of compressed bitmap.",
                ex);
        }
    }
}
