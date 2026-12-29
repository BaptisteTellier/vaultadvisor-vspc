namespace BaptisteTellier.Plugin.VaultAdvisor.Estimating;

public enum PointKind
{
    /// <summary>VSPC does not say it, and neither does the name of a file.</summary>
    Unknown,
    Full,
    Increment,
}

/// <summary>A restore point of one machine.</summary>
public readonly record struct ChainPoint(Guid ChainUid, DateTimeOffset At, long Bytes, PointKind Kind);

/// <summary>Reads the last full and the usual increment of a day from the restore points of a machine.</summary>
public static class ChainMeasure
{
    /// <summary>Six increments and a full are a week of a daily job. With fewer, one unusual day would decide.</summary>
    public const int MinIncrements = 6;

    private const int Week = 7;

    /// <summary>Null when the points do not tell enough.</summary>
    public static (long Full, long Daily)? Of(IReadOnlyCollection<ChainPoint> points, long sourceBytes)
    {
        // A machine can be in more than one job. The chain that is still written counts.
        var chain = points.Where(point => point.Bytes > 0).GroupBy(point => point.ChainUid).MaxBy(group => group.Max(point => point.At))?.OrderByDescending(point => point.At).ToList();
        if (chain is null)
            return null;

        // Without a kind the size tells it: nobody writes an increment of half a full every day. The full can be older than what
        // was read, and then the largest increment must not pass for it.
        var largest = chain.Max(point => point.Bytes);
        var smallestFull = Math.Max(largest / 2, sourceBytes / 10);
        bool IsFull(ChainPoint point) => point.Kind == PointKind.Full || (point.Kind == PointKind.Unknown && point.Bytes > smallestFull);

        var full = chain.Where(IsFull).Select(point => (long?)point.Bytes).FirstOrDefault();
        var increments = chain.Where(point => !IsFull(point)).ToList();
        if (full is null || increments.Count < MinIncrements)
            return null;

        // A job that runs several times a day has more than one increment for each day.
        var recent = increments.Where(point => chain[0].At - point.At < TimeSpan.FromDays(Week)).ToList();
        if (recent.Count <= Week)
            recent = increments.Take(MinIncrements).ToList();
        var perDay = Math.Max(1, recent.Count / (double)Week);
        return (full.Value, (long)Math.Round(recent.Average(point => (double)point.Bytes) * perDay));
    }
}
