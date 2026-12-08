using BenchmarkDotNet.Attributes;
using PaleyEngine;

namespace Benchmarks;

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
        _unsafeResult.ApplyLevelUnsafe(_level);

        return _unsafeResult.Tally();
    }

    [Benchmark]
    public long Safe()
    {
        _safeResult.ApplyLevel(_level);

        return _safeResult.Tally();
    }
}