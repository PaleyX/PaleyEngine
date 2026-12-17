using System.Diagnostics;
using PaleyEngine.Blazor.Models;
using PaleyEngine.Blazor.Services;

namespace PaleyEngine.Blazor.Tools;

public sealed class QueryRunner(QueryBuilder queryBuilder, QueryService queryService)
{
    public async Task<QueryExecutionResult> RunAsync(DesignCanvas canvas)
    {
        var xml = queryBuilder.Build(canvas);

        var signature = queryBuilder.BuildSignature(canvas);

        var sw = Stopwatch.StartNew();

        var result = await queryService.ExecuteAsync(xml);

        sw.Stop();

        if (result.QueryId == Guid.Empty)
        {
            throw new InvalidOperationException(
                "API did not return a query identifier.");
        }

        return new QueryExecutionResult(
            result.QueryId,
            signature,
            result.UniverseCount,
            result.SelectionCount,
            sw.Elapsed);
    }
}