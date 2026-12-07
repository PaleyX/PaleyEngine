


// This embeds the compression algorithm from Tyke and decompression
// algorithm from PaleyEngine and round trips them

//TASK: Modify if the algorithms change

namespace Tests;

public sealed class CompressionRoundTripTests
{
    [Fact]
    public void SparseBitmap_ShouldRoundTrip()
    {
        var bitmap = new byte[1000];

        bitmap[10] = 0x01;
        bitmap[50] = 0x80;
        bitmap[500] = 0x04;
        bitmap[750] = 0x10;

        RoundTripAndAssert(bitmap);
    }

    [Fact]
    public void DenseBitmap_ShouldRoundTrip()
    {
        var bitmap = new byte[1000];

        Array.Fill(bitmap, (byte)0xFF);

        RoundTripAndAssert(bitmap);
    }

    [Fact]
    public void MixedBitmap_ShouldRoundTrip()
    {
        var bitmap = new byte[2000];

        Array.Fill(bitmap, (byte)0xFF, 50, 300);
        Array.Fill(bitmap, (byte)0xFF, 1000, 500);

        bitmap[700] = 0x08;
        bitmap[800] = 0x40;

        RoundTripAndAssert(bitmap);
    }

    [Fact]
    public void Exact255ZeroRun_ShouldRoundTrip()
    {
        var bitmap = new byte[255];

        RoundTripAndAssert(bitmap);
    }

    [Fact]
    public void Exact255FFRun_ShouldRoundTrip()
    {
        var bitmap =
            Enumerable.Repeat((byte)0xFF, 255)
                .ToArray();

        RoundTripAndAssert(bitmap);
    }

    [Fact]
    public void RunLength256Zeros_ShouldRoundTrip()
    {
        var bitmap = new byte[256];

        RoundTripAndAssert(bitmap);
    }

    [Fact]
    public void RunLength256FF_ShouldRoundTrip()
    {
        var bitmap =
            Enumerable.Repeat((byte)0xFF, 256)
                .ToArray();

        RoundTripAndAssert(bitmap);
    }

    [Fact]
    public void Compressor_ShouldTrimTrailingZeros()
    {
        var bitmap = new byte[1000];

        bitmap[10] = 1;

        var compressed = new byte[4000];

        int compressedLength =
            CompressIt(bitmap, compressed, bitmap.Length);

        Assert.True(compressedLength < bitmap.Length);
    }

    [Fact]
    public void Compressor_ShouldHandleTrailingFFs()
    {
        var bitmap = new byte[1000];

        Array.Fill(bitmap, (byte)0xFF, 990, 10);

        RoundTripAndAssert(bitmap);
    }

    [Fact]
    public void Decompressor_ShouldMergeIntoExistingBuffer()
    {
        var original = new byte[100];

        original[10] = 0x01;
        original[20] = 0x02;

        var compressed = new byte[500];

        int compressedLength =
            CompressIt(original, compressed, original.Length);

        var destination = new byte[100];

        destination[10] = 0x80;
        destination[30] = 0x40;

        AddData(
            destination,
            compressed,
            0,
            compressedLength,
            original.Length);

        Assert.Equal((byte)0x81, destination[10]);
        Assert.Equal((byte)0x02, destination[20]);
        Assert.Equal((byte)0x40, destination[30]);
    }

    [Fact]
    public void UncompressedPath_WithExactFit_ShowsHackBehaviour()
    {
        var destination = new byte[100];

        var source = Enumerable
            .Repeat((byte)1, 100)
            .ToArray();

        AddData(
            destination,
            source,
            0,
            100,
            100);

        Assert.Equal(0, destination[99]);
    }

    [Fact]
    public void CompressedZeroRun_ShouldLeaveDestinationUntouched()
    {
        var destination =
            Enumerable.Repeat((byte)77, 255)
                .ToArray();

        byte[] compressed =
        [
            0,
            255
        ];

        AddData(
            destination,
            compressed,
            0,
            compressed.Length,
            255);

        Assert.All(
            destination,
            value => Assert.Equal((byte)77, value));
    }

    [Fact]
    public void CompressedFFRun_ShouldSetDestinationToFF()
    {
        var destination = new byte[255];

        byte[] compressed =
        [
            255,
            255
        ];

        AddData(
            destination,
            compressed,
            0,
            compressed.Length,
            255);

        Assert.All(
            destination,
            value => Assert.Equal((byte)255, value));
    }

    [Fact]
    public void LargeSparseBitmap_ShouldRoundTrip()
    {
        var bitmap = new byte[10000];

        for (int i = 0; i < bitmap.Length; i += 137)
        {
            bitmap[i] = 0x01;
        }

        RoundTripAndAssert(bitmap);
    }

    private static void RoundTripAndAssert(
        byte[] source)
    {
        var compressed =
            new byte[source.Length * 4];

        int compressedLength =
            CompressIt(
                source,
                compressed,
                source.Length);

        var destination =
            new byte[source.Length];

        AddData(
            destination,
            compressed,
            0,
            compressedLength,
            source.Length);

        Assert.Equal(source, destination);
    }

    private static int CompressIt(
        byte[] pin,
        byte[] pout,
        int bitmapLength)
    {
        int sequence = 0;

        int i = pin.Length - 1;
        int usedLength = bitmapLength;

        while (i >= 0)
        {
            if (pin[i] != 0)
                break;

            --usedLength;
            --i;
        }

        i = 0;
        int o = 0;

        while (i < usedLength)
        {
            if (i < usedLength && pin[i] == 255)
            {
                sequence = 0;

                while (i < usedLength &&
                       pin[i] == 255)
                {
                    ++i;

                    if (++sequence == 255)
                        break;
                }

                pout[o++] = 255;
                pout[o++] = Convert.ToByte(sequence);
            }

            if (i < usedLength && pin[i] == 0)
            {
                sequence = 0;

                while (i < usedLength &&
                       pin[i] == 0)
                {
                    ++i;

                    if (++sequence == 255)
                        break;
                }

                pout[o++] = 0;
                pout[o++] = Convert.ToByte(sequence);
            }

            if (i < usedLength &&
                pin[i] != 0 &&
                pin[i] != 255)
            {
                pout[o++] = pin[i++];
            }
        }

        return o;
    }

    private static void AddData(
        byte[] vector,
        byte[] data,
        int urnStart,
        int length,
        int uncompressedLength)
    {
        var pIn = 0;

        int offset = urnStart / 8;
        int pOut = offset;

        if (uncompressedLength <= length)
        {
            if (pOut + length >= vector.Length)
            {
                while (pOut + length >= vector.Length)
                {
                    --length;
                }
            }

            for (int l = 0; l < length; l++)
            {
                vector[pOut++] |= data[pIn++];
            }

            return;
        }

        int iSeq = 0;

        for (int l = 0; l < length;)
        {
            if (data[pIn] == 0xFF)
            {
                iSeq = data[++pIn];

                while (iSeq-- > 0)
                {
                    vector[pOut++] = 0xFF;
                }

                pIn++;
                l += 2;
            }
            else if (data[pIn] == 0)
            {
                iSeq = data[++pIn];

                pOut += iSeq;

                pIn++;
                l += 2;
            }
            else
            {
                vector[pOut++] |= data[pIn++];
                l++;
            }
        }
    }
}