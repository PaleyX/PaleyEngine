using PaleyEngine;
using PaleyEngine.Translations;
using System.Numerics;

namespace Tests.UrnTranslatorTests;

public sealed class UrnTranslatorTests
{
    [Fact]
    public void SingleBitTranslatesCorrectly()
    {
        using TranslationFixture fixture = new(
            [0b00000001],
            25, 1, 2, 3, 4, 5, 6, 7);

        byte[] result =
            UrnTranslator.BinaryPermToTemp(
                fixture.SourceFile,
                fixture.TranslationFile,
                256);

        Assert.True(IsBitSet(result, 25));
        Assert.Equal(1, CountBits(result));
    }

    [Fact]
    public void MultipleBitsTranslateCorrectly()
    {
        using TranslationFixture fixture = new(
            [0b00000111],
            10, 20, 30, 3, 4, 5, 6, 7);

        byte[] result =
            UrnTranslator.BinaryPermToTemp(
                fixture.SourceFile,
                fixture.TranslationFile,
                512);

        Assert.True(IsBitSet(result, 10));
        Assert.True(IsBitSet(result, 20));
        Assert.True(IsBitSet(result, 30));

        Assert.Equal(3, CountBits(result));
    }

    [Fact]
    public void EmptySourceProducesEmptyBitmap()
    {
        using TranslationFixture fixture = new(
            [0, 0, 0, 0],
            [.. Enumerable.Range(0, 32)]);

        byte[] result =
            UrnTranslator.BinaryPermToTemp(
                fixture.SourceFile,
                fixture.TranslationFile,
                256);

        Assert.Equal(0, CountBits(result));
    }

    [Fact]
    public void FirstUrnCanBeSet()
    {
        using TranslationFixture fixture = new(
            [1],
            0, 1, 2, 3, 4, 5, 6, 7);

        byte[] result =
            UrnTranslator.BinaryPermToTemp(
                fixture.SourceFile,
                fixture.TranslationFile,
                256);

        Assert.True(IsBitSet(result, 0));
    }

    [Fact]
    public void HighestUrnCanBeSet()
    {
        const int highestUrn = 10000;

        using TranslationFixture fixture = new(
            [1],
            highestUrn, 1, 2, 3, 4, 5, 6, 7);

        byte[] result =
            UrnTranslator.BinaryPermToTemp(
                fixture.SourceFile,
                fixture.TranslationFile,
                (highestUrn + 1L) * 4);

        Assert.True(IsBitSet(result, highestUrn));
        Assert.Equal(1, CountBits(result));
    }

    [Theory]
    [InlineData(9_999)]
    [InlineData(10_000)]
    [InlineData(10_001)]
    [InlineData(19_999)]
    [InlineData(20_000)]
    [InlineData(20_001)]
    public void BitAcrossBlockBoundary(int byteOffset)
    {
        byte[] source = new byte[byteOffset + 1];

        source[byteOffset] = 1;

        int translationCount =
            source.Length * 8;

        using TranslationFixture fixture = new(
            source,
            Enumerable.Range(
                0,
                translationCount).ToArray());

        byte[] result =
            UrnTranslator.BinaryPermToTemp(
                fixture.SourceFile,
                fixture.TranslationFile,
                translationCount * 4L);

        Assert.Equal(1, CountBits(result));
        Assert.True(IsBitSet(result, byteOffset * 8));
    }

    [Fact]
    public void HandlesSeveralEmptyBlocks()
    {
        byte[] source = new byte[50_000];

        source[49_999] = 1;

        int translationCount =
            source.Length * 8;

        using TranslationFixture fixture = new(
            source,
            [
                .. Enumerable.Range(
                    0,
                    translationCount)
            ]);

        byte[] result =
            UrnTranslator.BinaryPermToTemp(
                fixture.SourceFile,
                fixture.TranslationFile,
                translationCount * 4L);

        Assert.Equal(1, CountBits(result));
        Assert.True(IsBitSet(result, 49_999 * 8));
    }

    [Fact]
    public void NegativeTranslationThrows()
    {
        using TranslationFixture fixture = new(
            [1],
            -1, 1, 2, 3, 4, 5, 6, 7);

        Assert.Throws<PaleyEngineException>(
            () => UrnTranslator.BinaryPermToTemp(
                fixture.SourceFile,
                fixture.TranslationFile,
                256));
    }

    [Fact]
    public void IdentityTranslationPreservesBitCount()
    {
        Random random = new(12345);

        byte[] source = new byte[5000];
        random.NextBytes(source);

        using TranslationFixture fixture = new(
            source,
            [
                .. Enumerable.Range(
                    0,
                    source.Length * 8)
            ]);

        byte[] result =
            UrnTranslator.BinaryPermToTemp(
                fixture.SourceFile,
                fixture.TranslationFile,
                source.Length * 8L * 4L);

        Assert.Equal(
            CountBits(source),
            CountBits(result));
    }

    [Fact]
    public void EveryBytePatternTranslatesCorrectly()
    {
        for (int pattern = 0; pattern < 256; pattern++)
        {
            var sourceByte = (byte)pattern;

            using TranslationFixture fixture = new(
                [sourceByte],
                [.. Enumerable.Range(0, 8)]);

            byte[] result =
                UrnTranslator.BinaryPermToTemp(
                    fixture.SourceFile,
                    fixture.TranslationFile,
                    256);

            Assert.Equal(
                BitOperations.PopCount(sourceByte),
                CountBits(result));
        }
    }

    [Fact]
    public void RandomisedStressTest()
    {
        for (int seed = 0; seed < 1000; seed++)
        {
            Random random = new(seed);

            var source =
                new byte[random.Next(
                    1,
                    50_000)];

            random.NextBytes(source);

            using TranslationFixture fixture = new(
                source,
                [
                    .. Enumerable.Range(
                        0,
                        source.Length * 8)
                ]);

            var result =
                UrnTranslator.BinaryPermToTemp(
                    fixture.SourceFile,
                    fixture.TranslationFile,
                    source.Length * 8L * 4L);

            Assert.NotNull(result);

            Assert.Equal(
                CountBits(source),
                CountBits(result));
        }
    }

    [Fact]
    public void TempToPerm_TranslatesSelectedUrns()
    {
        // Temporary URNs 0, 2 and 4 are selected.
        var source = CreateVector(0, 2, 4);

        using TranslationFixture fixture = new(
            [],
            10, 11, 20, 21, 30, 31, 40, 41);

        byte[] result = UrnTranslator.TempToPerm(
            source,
            fixture.TranslationFile,
            maxPermUrn: 40);

        Assert.True(IsBitSet(result, 10));
        Assert.True(IsBitSet(result, 20));
        Assert.True(IsBitSet(result, 30));

        Assert.Equal(3, CountBits(result));
    }

    [Fact]
    public void TempToPerm_IncludesMaximumPermanentUrn()
    {
        var source = CreateVector(0);

        using TranslationFixture fixture = new(
            [],
            100);

        byte[] result = UrnTranslator.TempToPerm(
            source,
            fixture.TranslationFile,
            maxPermUrn: 100);

        Assert.True(IsBitSet(result, 100));
        Assert.Equal(1, CountBits(result));

        Assert.Equal(0, result.Length % 8);
    }

    [Fact]
    public void TempToPerm_RejectsNegativePermanentUrn()
    {
        var source = CreateVector(0);

        using TranslationFixture fixture = new(
            [],
            -1);

        Assert.Throws<PaleyEngineException>(() =>
            UrnTranslator.TempToPerm(
                source,
                fixture.TranslationFile,
                maxPermUrn: 100));
    }

    [Fact]
    public void TempToPerm_RejectsPermanentUrnAboveMaximum()
    {
        var source = CreateVector(0);

        using TranslationFixture fixture = new(
            [],
            101);

        Assert.Throws<PaleyEngineException>(() =>
            UrnTranslator.TempToPerm(
                source,
                fixture.TranslationFile,
                maxPermUrn: 100));
    }

    [Fact]
    public void TempToPerm_EmptySelectionProducesEmptyBitmap()
    {
        var source = CreateVector();

        using TranslationFixture fixture = new(
            [],
            0);

        byte[] result = UrnTranslator.TempToPerm(
            source,
            fixture.TranslationFile,
            maxPermUrn: 100);

        Assert.Equal(0, CountBits(result));
        Assert.Equal(0, result.Length % 8);
    }

    [Fact]
    public void PermToTemp_TranslatesSelectedPermanentUrns()
    {
        byte[] source = new byte[8];
        source[0] = 0b00101010;

        using TranslationFixture fixture = new(
            [],
            0, 10, 0, 20, 0, 30);

        var destination = CreateVector();

        UrnTranslator.PermToTemp(
            source,
            fixture.TranslationFile,
            maxTempUrn: 30,
            destination);

        byte[] result = destination.GetBuffer();

        Assert.True(IsBitSet(result, 10));
        Assert.True(IsBitSet(result, 20));
        Assert.True(IsBitSet(result, 30));

        Assert.Equal(3, CountBits(result));
        Assert.Equal(0, result.Length % 8);
    }

    [Fact]
    public void PermToTemp_SkipsMissingPermanentUrns()
    {
        byte[] source = new byte[8];
        source[0] = 0b10001110;

        using TranslationFixture fixture = new(
            [],
            0, 10, 0, 20);

        var destination = CreateVector();

        UrnTranslator.PermToTemp(
            source,
            fixture.TranslationFile,
            maxTempUrn: 30,
            destination);

        byte[] result = destination.GetBuffer();

        Assert.True(IsBitSet(result, 10));
        Assert.True(IsBitSet(result, 20));

        Assert.Equal(2, CountBits(result));
    }

    [Fact]
    public void PermToTemp_IncludesMaximumTemporaryUrn()
    {
        byte[] source = new byte[8];
        source[0] = 0b00000010;

        using TranslationFixture fixture = new(
            [],
            0, 100);

        var destination = CreateVector();

        UrnTranslator.PermToTemp(
            source,
            fixture.TranslationFile,
            maxTempUrn: 100,
            destination);

        byte[] result = destination.GetBuffer();

        Assert.True(IsBitSet(result, 100));
        Assert.Equal(1, CountBits(result));
        Assert.Equal(0, result.Length % 8);
    }

    [Fact]
    public void PermToTemp_RejectsNegativeTemporaryUrn()
    {
        byte[] source = new byte[8];
        source[0] = 0b00000010;

        using TranslationFixture fixture = new(
            [],
            0, -1);

        var destination = CreateVector();

        Assert.Throws<PaleyEngineException>(() =>
            UrnTranslator.PermToTemp(
                source,
                fixture.TranslationFile,
                maxTempUrn: 100,
                destination));
    }

    [Fact]
    public void PermToTemp_RejectsTemporaryUrnAboveMaximum()
    {
        byte[] source = new byte[8];
        source[0] = 0b00000010;

        using TranslationFixture fixture = new(
            [],
            0, 101);

        var destination = CreateVector();

        Assert.Throws<PaleyEngineException>(() =>
            UrnTranslator.PermToTemp(
                source,
                fixture.TranslationFile,
                maxTempUrn: 100,
                destination));
    }

    [Fact]
    public void PermToTemp_RejectsIncompleteTranslationEntry()
    {
        byte[] source = new byte[8];
        source[0] = 0b00000010;

        using TranslationFixture fixture = new(
            [],
            0);

        using (var stream = new FileStream(
            fixture.TranslationFile,
            FileMode.Append,
            FileAccess.Write))
        {
            stream.Write([0x01, 0x02]);
        }

        var destination = CreateVector();

        Assert.Throws<PaleyEngineException>(() =>
            UrnTranslator.PermToTemp(
                source,
                fixture.TranslationFile,
                maxTempUrn: 100,
                destination));
    }

    private static bool IsBitSet(
        byte[] buffer,
        int bit)
    {
        int byteOffset = bit / 8;
        int bitOffset = bit % 8;

        return
            (buffer[byteOffset] &
             (1 << bitOffset)) != 0;
    }

    private static int CountBits(IEnumerable<byte> buffer)
    {
        return buffer.Sum(
            value => BitOperations.PopCount(value));
    }

    /// <summary>
    /// Creates a BitVector containing the specified temporary URNs.
    /// </summary>
    private static BitVector CreateVector(params int[] temporaryUrns)
    {
        const int vectorLength = 64;

        var vector = new BitVector(
            dataPathname: "",
            fileLength: vectorLength,
            fileSplit: vectorLength,
            bitmapLength: vectorLength);

        var buffer = vector.GetBuffer();

        foreach (int urn in temporaryUrns)
        {
            buffer[urn / 8] |=
                (byte)(1 << (urn % 8));
        }

        return vector;
    }

    private sealed class TranslationFixture : IDisposable
    {
        public string SourceFile { get; }

        public string TranslationFile { get; }

        public TranslationFixture(
            byte[] source,
            params int[] translations)
        {
            SourceFile =
                Path.GetTempFileName();

            TranslationFile =
                Path.GetTempFileName();

            File.WriteAllBytes(
                SourceFile,
                source);

            using FileStream stream = new(
                TranslationFile,
                FileMode.Create,
                FileAccess.Write);

            using BinaryWriter writer =
                new(stream);

            foreach (int translation in translations)
            {
                writer.Write(translation);
            }
        }

        public void Dispose()
        {
            if (File.Exists(SourceFile))
            {
                File.Delete(SourceFile);
            }

            if (File.Exists(TranslationFile))
            {
                File.Delete(TranslationFile);
            }
        }
    }
}