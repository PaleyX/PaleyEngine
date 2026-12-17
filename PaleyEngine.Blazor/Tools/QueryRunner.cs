using System.Diagnostics;
using PaleyEngine.Blazor.Models;
using PaleyEngine.Blazor.Services;
using PaleyEngine.Blazor.Designer;

namespace PaleyEngine.Blazor.Tools;

public sealed class QueryRunner(
    QueryBuilder queryBuilder,
    QueryService queryService,
    DesignerSession designerSession)
{
    public async Task<QueryExecutionResult> RunAsync(
        DesignCanvas canvas)
    {
        var xml = queryBuilder.Build(canvas);

        var signature = queryBuilder.BuildSignature(canvas);

        var sw = Stopwatch.StartNew();

        var result =
            await queryService.ExecuteAsync(
                xml,
                designerSession.SessionId);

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