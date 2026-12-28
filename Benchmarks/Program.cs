using BenchmarkDotNet.Running;

namespace Benchmarks;

internal class Program
{
    static void Main(string[] args)
    {
        //BenchmarkRunner.Run<ApplyLevelBenchmarks>();
        //BenchmarkRunner.Run<BitmapCompressionBenchmarks>();
        BenchmarkRunner.Run<RealBitmapCompressionBenchmarks>();
    }
}