namespace BaptisteTellier.Plugin.VaultAdvisor.Estimating;

public enum VaultEdition
{
    Unknown,
    Foundation,
    Advanced,
    Archive,
}

/// <summary>What a copy in the vault keeps, and what is assumed where nothing was measured.</summary>
public sealed class SizingProfile
{
    /// <summary>Daily restore points.</summary>
    public int RetentionDays { get; set; } = 30;

    public int Weekly { get; set; }

    public int Monthly { get; set; }

    public int Yearly { get; set; }

    /// <summary>How long blocks stay locked beyond their time, because the immutability is renewed for a whole period at once.</summary>
    public int BlockGenerationDays { get; set; } = 10;

    /// <summary>The size of a daily increment as a share of the full. Only for a machine that was not measured.</summary>
    public double ChangePercent { get; set; } = 5;

    /// <summary>What compression and deduplication save. Only for a machine that was not measured.</summary>
    public double ReductionPercent { get; set; } = 50;

    /// <summary>How much the data grows in a year.</summary>
    public double GrowthPercent { get; set; } = 15;

    /// <summary>Why the profile cannot be used, or null.</summary>
    public string? Problem() =>
        RetentionDays is < 1 or > 3650 ? "The retention is between 1 and 3650 days."
        : Weekly is < 0 or > 520 || Monthly is < 0 or > 240 || Yearly is < 0 or > 50 ? "Choose up to 520 weekly, 240 monthly and 50 yearly restore points."
        : BlockGenerationDays is < 10 or > 30 ? "The block generation period is between 10 and 30 days."
        : ChangePercent is not (>= 0 and <= 100) ? "The daily change is between 0 and 100 percent."
        : ReductionPercent is not (>= 0 and <= 95) ? "The data reduction is between 0 and 95 percent."
        : GrowthPercent is not (>= 0 and <= 200) ? "The yearly growth is between 0 and 200 percent."
        : null;
}

/// <summary>What the backups of one or more machines weigh, after compression: one full, and the increment of one day.</summary>
public readonly record struct Workload(double Full, double Daily)
{
    /// <summary>The measured machines as they are, and the others from their source data.</summary>
    public static Workload Of(long measuredFull, long measuredDaily, long otherSource, SizingProfile profile)
    {
        var full = otherSource * (1 - profile.ReductionPercent / 100);
        return new Workload(measuredFull + full, measuredDaily + full * profile.ChangePercent / 100);
    }
}

/// <summary>The parts of a copy, in bytes.</summary>
public readonly record struct CopySize(double Full, double Daily, double Longer, double Immutability)
{
    public double Total => Full + Daily + Longer + Immutability;
}

/// <summary>
/// The size of a copy in the vault, by the rules that Veeam's calculator showed for direct to object storage (2026-12-29; its
/// results are in the tests). A full there is a list of pointers: only the oldest restore point brings all its blocks, and a
/// later one brings what is new since the one before.
/// </summary>
public static class Sizing
{
    /// <summary>The vault keeps every copy immutable for at least this long, so a shorter retention frees nothing earlier.</summary>
    public const int MinVaultDays = 30;

    // What a restore point brings, in daily increments, and never more than a full.
    private const int WeeklySteps = 3;
    private const int MonthlySteps = 5;
    private const int YearlySteps = 18;

    public static long Bytes(Workload workload, SizingProfile profile, int afterMonths = 0) =>
        (long)Math.Round(Of(workload, profile).Total * Math.Pow(1 + profile.GrowthPercent / 100, afterMonths / 12d));

    public static CopySize Of(Workload workload, SizingProfile profile) => Of(workload, profile, WholeWeeks(Math.Max(profile.RetentionDays, MinVaultDays), 7), profile.BlockGenerationDays);

    /// <summary><c>dailyPoints</c> is the length of the chain. A restore point inside it exists already and costs nothing.</summary>
    internal static CopySize Of(Workload workload, SizingProfile profile, int dailyPoints, int blockGenerationDays)
    {
        // The day of each restore point that is as old as the chain or older, with the most and the fewest steps it stands for:
        // the twelfth month is the first year too.
        var points = new SortedDictionary<int, (int Most, int Fewest)>();
        void Add(int count, int steps, Func<int, int> dayOf)
        {
            for (var number = 1; number <= count; number++)
            {
                var day = dayOf(number);
                if (day >= dailyPoints)
                    points[day] = points.TryGetValue(day, out var known) ? (Math.Max(known.Most, steps), Math.Min(known.Fewest, steps)) : (steps, steps);
            }
        }

        Add(profile.Weekly, WeeklySteps, number => number * 7);
        Add(profile.Monthly, MonthlySteps, number => WholeWeeks(number * 365, 84));
        Add(profile.Yearly, YearlySteps, number => WholeWeeks(number * 365, 7));

        double Step(int steps) => Math.Min(steps * workload.Daily, workload.Full);
        var older = points.Where(point => point.Key > dailyPoints).ToList();
        var longer = 0d;
        if (older.Count > 0)
        {
            // The oldest one is the full. The start of the chain then is a step like the others, of its own kind or of the kind before it.
            longer = older.SkipLast(1).Sum(point => Step(point.Value.Most)) + Step(points.TryGetValue(dailyPoints, out var start) ? start.Most : older[0].Value.Fewest);
        }

        return new CopySize(workload.Full, (dailyPoints - 1) * workload.Daily, longer, blockGenerationDays * workload.Daily);
    }

    /// <summary>The days of the weeks that hold <c>amount / perWeek</c>, rounded up.</summary>
    private static int WholeWeeks(int amount, int perWeek) => (amount + perWeek - 1) / perWeek * 7;
}

/// <summary>Cents per TB and month: what the provider pays, and what the tenant pays.</summary>
public readonly record struct Price(long Cost, long Sale);

public sealed record PriceBook(string Currency, Dictionary<VaultEdition, Price> ByEdition)
{
    /// <summary>The quota of a vault in VSPC counts in units of 1024, and so does this.</summary>
    public const double Terabyte = 1024d * 1024 * 1024 * 1024;

    public Price Of(VaultEdition edition) => ByEdition.GetValueOrDefault(edition);

    /// <summary>What a month costs, in cents.</summary>
    public Price Monthly(VaultEdition edition, long bytes)
    {
        var price = Of(edition);
        return new Price(Amount(price.Cost, bytes), Amount(price.Sale, bytes));
    }

    private static long Amount(long centsPerTerabyte, long bytes) => (long)Math.Round(centsPerTerabyte * (bytes / Terabyte), MidpointRounding.AwayFromZero);
}
