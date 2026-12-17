namespace PaleyEngine.Blazor.Tools;

public static class Stats
{
    public static double Percentage(
        long count,
        long total)
    {
        return total > 0
            ? 100.0 * count / total
            : 0;
    }

    public static double Index(
        long universe,
        long selection,
        long universeCount,
        long selectionCount)
    {
        var universePct =
            Percentage(universe, universeCount);

        var selectionPct =
            Percentage(selection, selectionCount);

        return universePct > 0
            ? selectionPct / universePct
            : 0;
    }

    public static double ZScore(
        long universe,
        long selection,
        long universeCount,
        long selectionCount,
        long selectionSum)
    {
        if (universeCount <= 0 ||
            selectionCount <= 0 ||
            selectionSum <= 0)
        {
            return 0;
        }

        var universePct =
            (double)universe / universeCount;

        var selectionPct =
            (double)selection / selectionCount;

        if (universePct <= 0 ||
            universePct >= 1)
        {
            return 0;
        }

        // Based on the revised OmniCount calculation,
        // following John Murray's advice, 03-02-16.
        //
        // selectionSum is the sum of the selection
        // counts across all values in the profile,
        // not the query selection count.

        var variance =
            universePct *
            (1.0 - universePct) /
            selectionSum;

        return (selectionPct - universePct) /
               Math.Sqrt(variance);
    }
}