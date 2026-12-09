using LegacyCode;
using PaleyEngine;

namespace Tests;

public sealed class ApplyLevelTests
{
    [Fact]
    public void ApplyLevel_MatchesLegacyImplementation()
    {
        var random = new Random(12345);

        for (var iteration = 0; iteration < 10_000; iteration++)
        {
            var result = CreateRandomVector(random);
            var level = CreateRandomVector(random);

            var safe = result.Clone();
            var legacy = result.Clone();

            safe.ApplyLevel(level);

            LegacyAlgorithms.ApplyLevelUnsafe(
                legacy.GetBuffer(),
                level.GetBuffer(),
                legacy.Length);

            Assert.True(
                safe.GetBuffer().SequenceEqual(legacy.GetBuffer()),
                $"Mismatch on iteration {iteration}");
        }
    }

    [Fact]
    public void ApplyLevel_MatchesLegacyImplementation_WithSparseLevelBitmap()
    {
        var random = new Random(54321);

        for (var iteration = 0; iteration < 10_000; iteration++)
        {
            var result = CreateRandomVector(random);
            var level = CreateSparseLevelVector(random);

            var safe = result.Clone();
            var legacy = result.Clone();

            safe.ApplyLevel(level);

            LegacyAlgorithms.ApplyLevelUnsafe(
                legacy.GetBuffer(),
                level.GetBuffer(),
                legacy.Length);

            Assert.True(
                safe.GetBuffer().SequenceEqual(legacy.GetBuffer()),
                $"Mismatch on iteration {iteration}");
        }
    }

    [Fact]
    public void ApplyLevel_MatchesLegacyImplementation_WhenLevelBitmapContainsOnlyBoundaryBits()
    {
        var random = new Random(99999);

        for (var iteration = 0; iteration < 10_000; iteration++)
        {
            var result = CreateRandomVector(random);
            var level = CreateSingleBitLevelVector(random);

            var safe = result.Clone();
            var legacy = result.Clone();

            safe.ApplyLevel(level);

            LegacyAlgorithms.ApplyLevelUnsafe(
                legacy.GetBuffer(),
                level.GetBuffer(),
                legacy.Length);

            Assert.True(
                safe.GetBuffer().SequenceEqual(legacy.GetBuffer()),
                $"Mismatch on iteration {iteration}");
        }
    }

    [Fact]
    public void ApplyLevel_MatchesLegacyImplementation_AcrossByteBoundary()
    {
        var result = new BitVector(
            string.Empty,
            2,
            0,
            2);

        var level = new BitVector(
            string.Empty,
            2,
            0,
            2);

        result.GetBuffer()[1] = 0x01;
        level.GetBuffer()[0] = 0x80;

        var safe = result.Clone();
        var legacy = result.Clone();

        safe.ApplyLevel(level);

        LegacyAlgorithms.ApplyLevelUnsafe(
            legacy.GetBuffer(),
            level.GetBuffer(),
            legacy.Length);

        Assert.True(
            safe.GetBuffer().SequenceEqual(legacy.GetBuffer()));
    }

    private static BitVector CreateRandomVector(Random random)
    {
        var vector = new BitVector(
            string.Empty,
            1024,
            0,
            1024);

        random.NextBytes(vector.GetBuffer());

        return vector;
    }

    private static BitVector CreateSparseLevelVector(Random random)
    {
        var vector = new BitVector(
            string.Empty,
            1024,
            0,
            1024);

        var buffer = vector.GetBuffer();

        for (var i = 0; i < buffer.Length; i++)
        {
            buffer[i] = random.Next(20) == 0
                ? (byte)(1 << random.Next(8))
                : (byte)0;
        }

        return vector;
    }

    private static BitVector CreateSingleBitLevelVector(Random random)
    {
        var vector = new BitVector(
            string.Empty,
            1024,
            0,
            1024);

        var buffer = vector.GetBuffer();

        for (var i = 0; i < buffer.Length; i++)
        {
            buffer[i] = (byte)(1 << random.Next(8));
        }

        return vector;
    }
}