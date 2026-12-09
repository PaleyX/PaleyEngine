using BenchmarkDotNet.Attributes;
using LegacyCode;
using PaleyEngine;

namespace Benchmarks;

// Benchmarked against the original unsafe implementation.
// Performance differences were small and inconsistent across
// vector sizes, so the safe implementation was retained.
//
// The safe implementation has been validated against the original
// unsafe implementation using extensive randomized and edge-case tests.
// The unsafe version is retained in the LegacyCode project solely for
// benchmarking and historical reference.
//
[SimpleJob(invocationCount: 100, iterationCount: 20)]
[MemoryDiagnoser]
public class ApplyLevelBenchmarks
{
    private BitVector _result = null!;
    private BitVector _level = null!;

    private BitVector _safeResult = null!;
    private BitVector _unsafeResult = null!;

    [Params(
        1_024,
        8_192,
        65_536,
        262_144)]
    public int Length { get; set; }

    [GlobalSetup]
    public void GlobalSetup()
    {
        var random = new Random(12345);

        _result = new BitVector(
            string.Empty,
            Length,
            0,
            Length);

        _level = new BitVector(
            string.Empty,
            Length,
            0,
            Length);

        random.NextBytes(_result.GetBuffer());

        var levelBuffer = _level.GetBuffer();

        for (var i = 0; i < levelBuffer.Length; i++)
        {
            levelBuffer[i] = random.Next(20) == 0
                ? (byte)(1 << random.Next(8))
                : (byte)0;
        }
    }

    [IterationSetup]
    public void IterationSetup()
    {
        _safeResult = _result.Clone();
        _unsafeResult = _result.Clone();
    }

    [Benchmark(Baseline = true)]
    public long LegacyUnsafe()
    {
        LegacyAlgorithms.ApplyLevelUnsafe(
            _unsafeResult.GetBuffer(),
            _level.GetBuffer(),
            _unsafeResult.Length);

        return _unsafeResult.Tally();
    }

    [Benchmark]
    public long Safe()
    {
        _safeResult.ApplyLevel(_level);

        return _safeResult.Tally();
    }
}