using BenchmarkDotNet.Running;
using PaleyEngine.Benchmarks;

namespace Benchmarks;

internal class Program
{
    static void Main(string[] args)
    {
        //BenchmarkRunner.Run<ApplyLevelBenchmarks>();
        //BenchmarkRunner.Run<BitmapCompressionBenchmarks>();
        //BenchmarkRunner.Run<RealBitmapCompressionBenchmarks>();
        BenchmarkRunner.Run<PermToTempBenchmarks>();
    }
}