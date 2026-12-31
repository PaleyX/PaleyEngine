using System.Buffers;
using System.IO.MemoryMappedFiles;
using System.Numerics;
using System.Runtime.InteropServices;

namespace PaleyEngine.Translations;

internal static class UrnTranslator
{
    /// <summary>
    /// Number of source bytes processed in a single block.
    ///
    /// Each source byte requires 8 translation Int32 values.
    /// A block of 10,000 bytes therefore requires 80,000
    /// translation entries.
    /// </summary>
    private const int SourceBlockBytes = 10_000;

    internal static byte[] BinaryPermToTemp(
        string sourcePath,
        string translationPath,
        long length)
    {
        return Translate(
            sourcePath,
            translationPath,
            length);
    }

    internal static void BinaryTempToPerm(
        string sourcePath,
        string objectPath,
        string translationPath,
        long length)
    {
        byte[] buffer = Translate(
            sourcePath,
            translationPath,
            length);

        Dump(buffer, objectPath);
    }

    /// <summary>
    /// Translates a temporary-URN bitmap into a permanent-URN bitmap.
    /// The destination includes URNs from zero through MaxPermUrn.
    /// </summary>
    internal static byte[] TempToPerm(
        BitVector source,
        string translationPath,
        long maxPermUrn)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(translationPath);
        ArgumentOutOfRangeException.ThrowIfNegative(maxPermUrn);

        // One bit per permanent URN, including MaxPermUrn.
        long byteLength = checked((maxPermUrn / 8) + 1);

        // Preserve the engine's 8-byte bitmap alignment.
        byteLength = checked(((byteLength + 7) / 8) * 8);

        if (byteLength > Array.MaxLength)
        {
            throw new PaleyEngineException(
                "Permanent-URN bitmap exceeds supported array size.");
        }

        var bitmap = new byte[(int)byteLength];

        using var stream = new FileStream(
            translationPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read);

        using var reader = new BinaryReader(stream);

        foreach (long temporaryUrn in source.EnumerateSetBits())
        {
            // Each temporary URN maps to one Int32 permanent URN.
            long position = checked(temporaryUrn * sizeof(int));

            stream.Seek(position, SeekOrigin.Begin);

            int permanentUrn = reader.ReadInt32();

            if (permanentUrn < 0 || permanentUrn > maxPermUrn)
            {
                throw new PaleyEngineException(
                    $"Invalid permanent URN {permanentUrn} " +
                    $"for temporary URN {temporaryUrn}.");
            }

            int byteIndex = permanentUrn / 8;
            int bitIndex = permanentUrn % 8;

            bitmap[byteIndex] |= (byte)(1 << bitIndex);
        }

        return bitmap;
    }

    /// <summary>
    /// Translates a permanent-URN bitmap directly into a BitVector
    /// using the current database's PermTemp translation file.
    ///
    /// Permanent URNs identify records across database rebuilds.
    /// Temporary URNs identify positions in the current database.
    ///
    /// Each permanent URN addresses an Int32 translation entry at
    /// permanentUrn * sizeof(int).
    ///
    /// Temporary URNs start at 1. A zero mapping indicates that
    /// the permanent URN no longer exists in the current database.
    ///
    /// An offset at or beyond the translation file's end likewise
    /// indicates an absent record. Both cases are skipped.
    ///
    /// Negative mappings, temporary URNs exceeding MaxTempUrn,
    /// and incomplete Int32 entries indicate invalid translation data.
    ///
    /// The destination BitVector determines the bitmap's physical
    /// length. MaxTempUrn defines the valid logical URN range.
    ///
    /// The destination must be a newly created, empty BitVector.
    /// </summary>
    /// <param name="permanentBitmap">
    /// Bitmap containing the saved permanent-URN selection.
    /// </param>
    /// <param name="translationPath">
    /// Path to the current database's PermTemp translation file.
    /// </param>
    /// <param name="maxTempUrn">
    /// Highest valid temporary URN, inclusive.
    /// </param>
    /// <param name="destination">
    /// Fresh BitVector receiving the translated selection.
    /// </param>
    internal static void PermToTemp(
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


    private static byte[] Translate(
        string sourcePath,
        string translationPath,
        long length)
    {
        //
        // One destination bit is required for each translated urn.
        // Translation files contain Int32 urn identifiers.
        //
        long objectLength =
            (long)Math.Ceiling(
                ((double)length / 4d) / 8d);

        //
        // Existing bitmap code assumes 8-byte alignment.
        //
        while ((objectLength % 8) != 0)
        {
            objectLength++;
        }

        byte[] objectBuffer =
            new byte[objectLength];

        byte[] sourceBuffer =
            ArrayPool<byte>.Shared.Rent(
                SourceBlockBytes);

        int[] translationBuffer =
            ArrayPool<int>.Shared.Rent(
                SourceBlockBytes * 8);

        try
        {
            using FileStream sourceStream = new(
                sourcePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read);

            using FileStream translationStream = new(
                translationPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read);

            //
            // Must be outside the loop.
            // The original implementation accumulated skipped
            // zero bytes across block boundaries.
            //
            long seekTo = 0;

            while (true)
            {
                int sourceRead =
                    sourceStream.Read(
                        sourceBuffer,
                        0,
                        SourceBlockBytes);

                if (sourceRead == 0)
                {
                    break;
                }

                long sourcePointer = 0;
                int elements = sourceRead;

                //
                // Skip leading zero bytes.
                //
                while (true)
                {
                    if (sourceBuffer[sourcePointer] != 0)
                    {
                        break;
                    }

                    seekTo++;
                    elements--;

                    if (elements == 0)
                    {
                        break;
                    }

                    sourcePointer++;
                }

                if (elements == 0)
                {
                    if (sourceRead < SourceBlockBytes)
                    {
                        break;
                    }

                    continue;
                }

                if (seekTo > 0)
                {
                    translationStream.Seek(
                        seekTo * 8 * sizeof(int),
                        SeekOrigin.Current);
                }

                seekTo = 0;

                long todo = elements * 8;

                //
                // Read directly into the Int32 buffer.
                //
                var translationBytes =
                    MemoryMarshal.AsBytes(
                        translationBuffer.AsSpan());

                int requiredBytes =
                    (int)(todo * sizeof(int));

                ReadUpTo(
                    translationStream,
                    translationBytes[..requiredBytes]);

                //
                // Preserve original behaviour exactly.
                //
                int read =
                    requiredBytes / sizeof(int);

                elements =
                    Math.Min(read, elements);

                //
                // Process each source byte.
                //
                for (long i = 0; i < elements; i++)
                {
                    byte sourceByte =
                        sourceBuffer[sourcePointer++];

                    if (sourceByte == 0)
                    {
                        continue;
                    }

                    long translationOffset = i * 8;

                    //
                    // Preserve original bit-processing logic.
                    //
                    for (int bit = 0; bit <= 7; bit++)
                    {
                        if ((sourceByte & (1 << bit)) == 0)
                        {
                            continue;
                        }

                        int translatedUrn =
                            translationBuffer[
                                translationOffset + bit];

                        if (translatedUrn < 0)
                        {
                            throw new PaleyEngineException(
                                "Translation buffer error");
                        }

                        long byteOffset =
                            translatedUrn / 8;

                        int bitOffset =
                            translatedUrn % 8;

                        if (byteOffset < objectBuffer.Length)
                        {
                            objectBuffer[byteOffset] |=
                                (byte)(1 << bitOffset);
                        }
                    }
                }

                if (sourceRead < SourceBlockBytes)
                {
                    break;
                }
            }

            return objectBuffer;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(
                sourceBuffer,
                clearArray: false);

            ArrayPool<int>.Shared.Return(
                translationBuffer,
                clearArray: false);
        }
    }

    /// <summary>
    /// Reads until the requested span is full or EOF is reached.
    /// The original implementation ignored short reads so this
    /// method preserves that behaviour.
    /// </summary>
    private static int ReadUpTo(
        Stream stream,
        Span<byte> buffer)
    {
        int total = 0;

        while (total < buffer.Length)
        {
            int read =
                stream.Read(
                    buffer[total..]);

            if (read == 0)
            {
                break;
            }

            total += read;
        }

        return total;
    }

    /// <summary>
    /// Writes the translated bitmap to disk.
    /// </summary>
    private static void Dump(
        byte[] buffer,
        string pathname)
    {
        using FileStream stream = new(
            pathname,
            FileMode.Create,
            FileAccess.Write,
            FileShare.Read);

        stream.Write(buffer);
    }
}