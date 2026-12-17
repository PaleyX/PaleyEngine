using Microsoft.Extensions.Caching.Memory;

namespace PaleyEngine.Api.Query;

public sealed class QueryResultStore(IMemoryCache cache)
{
    public Guid Add(QueryResult result)
    {
        var id = Guid.NewGuid();

        cache.Set(
            id,
            result,
            TimeSpan.FromMinutes(30));

        return id;
    }

    public QueryResult? Get(Guid id)
    {
        return cache.Get<QueryResult>(id);
    }

    public void Remove(Guid id)
    {
        cache.Remove(id);
    }
}