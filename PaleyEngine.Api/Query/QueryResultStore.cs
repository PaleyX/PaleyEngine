using Microsoft.Extensions.Caching.Memory;

namespace PaleyEngine.Api.Query;

public sealed class QueryResultStore(IMemoryCache cache)
{
    public Guid Add(Guid sessionId, QueryResult result)
    {
        var queryId = Guid.NewGuid();

        var entry = new StoredQueryResult(
            queryId,
            result);

        cache.Set(
            sessionId,
            entry,
            TimeSpan.FromMinutes(30));

        return queryId;
    }

    public QueryResult? Get(
        Guid sessionId,
        Guid queryId)
    {
        var entry =
            cache.Get<StoredQueryResult>(
                sessionId);

        if (entry?.QueryId != queryId)
        {
            return null;
        }

        return entry.Result;
    }

    public void Remove(Guid sessionId)
    {
        cache.Remove(sessionId);
    }

    private sealed record StoredQueryResult(
        Guid QueryId,
        QueryResult Result);
}