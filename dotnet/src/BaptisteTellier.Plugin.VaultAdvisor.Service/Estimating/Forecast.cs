namespace BaptisteTellier.Plugin.VaultAdvisor.Estimating;

public readonly record struct UsageSample(DateOnly Day, long Bytes);

/// <summary>How a vault grows, and the day it reaches its quota. <c>FullOn</c> is null when that is not in sight.</summary>
public readonly record struct UsageTrend(long BytesPerDay, DateOnly? FullOn);

public static class Forecast
{
    /// <summary>Fewer days than this are no trend.</summary>
    public const int MinDays = 7;

    /// <summary>What happened before does not tell how the vault grows today: a first copy, or an old retention.</summary>
    public const int Window = 60;

    private const int Horizon = 5 * 365;

    /// <summary>The straight line through the last days. Null while there are too few.</summary>
    public static UsageTrend? Of(IReadOnlyCollection<UsageSample> samples, long? quota)
    {
        if (samples.Count == 0)
            return null;
        var last = samples.Max(sample => sample.Day);
        var recent = samples.Where(sample => last.DayNumber - sample.Day.DayNumber < Window).ToList();
        if (recent.Count < 3 || last.DayNumber - recent.Min(sample => sample.Day.DayNumber) < MinDays)
            return null;

        var meanDay = recent.Average(sample => (double)sample.Day.DayNumber);
        var meanBytes = recent.Average(sample => (double)sample.Bytes);
        var slope = recent.Sum(sample => (sample.Day.DayNumber - meanDay) * (sample.Bytes - meanBytes)) / recent.Sum(sample => Math.Pow(sample.Day.DayNumber - meanDay, 2));

        var current = recent.First(sample => sample.Day == last).Bytes;
        DateOnly? full = null;
        if (quota is { } limit && slope > 0)
        {
            var days = Math.Max(0, (limit - current) / slope);
            if (days <= Horizon)
                full = last.AddDays((int)Math.Ceiling(days));
        }

        return new UsageTrend((long)Math.Round(slope), full);
    }
}
