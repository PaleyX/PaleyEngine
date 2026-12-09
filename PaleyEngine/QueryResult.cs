namespace PaleyEngine;

/// <summary>
/// Represents the outcome of a query execution.
///
/// The result retains the underlying bitmap so that further
/// operations, such as URN export, profiling and crosstab
/// generation, can be performed without rerunning the query.
/// </summary>
public sealed class QueryResult
{
    private readonly BitVector _bitVector;

    internal QueryResult(
        BitVector bitVector,
        long universeCount,
        long selectionCount)
    {
        _bitVector = bitVector;

        UniverseCount = universeCount;
        SelectionCount = selectionCount;
    }

    /// <summary>
    /// Number of records available before any selection logic is applied.
    /// </summary>
    public long UniverseCount { get; }

    /// <summary>
    /// Number of records remaining after all selection logic and level
    /// processing have been applied.
    /// </summary>
    public long SelectionCount { get; }

    internal BitVector BitVector => _bitVector;
}