using System.Globalization;
using BaptisteTellier.Plugin.VaultAdvisor.Estimating;
using BaptisteTellier.Plugin.VaultAdvisor.Settings;
using Microsoft.EntityFrameworkCore;

namespace BaptisteTellier.Plugin.VaultAdvisor.Storage;

/// <summary>
/// A tenant with all its machines that have a backup. All from <c>Uncovered</c> on is about the ones without a second copy:
/// <c>FullBytes</c> and <c>DailyBytes</c> of the measured ones, and <c>OtherSourceBytes</c> of the rest.
/// </summary>
public sealed record TenantSummary(Guid CompanyUid, string CompanyName, int Machines, int Uncovered, long SourceBytes, long BackupBytes, int Measured, long FullBytes, long DailyBytes, long OtherSourceBytes);

public sealed record TenantOpportunity(TenantSummary Tenant, long EstimatedBytes, Price Monthly, Deal Deal)
{
    /// <summary>There is still something to sell.</summary>
    public bool IsOpen => Deal.Stage is DealStage.ToContact or DealStage.Proposed;
}

public sealed record VaultView(VaultRecord Vault, int? UsedPercent, UsageTrend? Trend, Price Monthly, bool AtRisk);

public sealed record SimulatedMonth(int Month, long Bytes, Price Price);

public sealed record SimulationResult(string CompanyName, int TenantMachines, IReadOnlyList<MachineRecord> Machines, long SourceBytes, int Measured, CopySize Parts, IReadOnlyList<SimulatedMonth> Months);

/// <summary>What the pages show, from the store and the settings.</summary>
public sealed class AdvisorQueries(IDbContextFactory<AdvisorDbContext> databases, TimeProvider clock)
{
    /// <summary>A vault that is full within this time needs a word with the tenant.</summary>
    public const int RiskDays = 30;

    public DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    public async Task<List<TenantSummary>> TenantsAsync(CancellationToken ct)
    {
        await using var db = await databases.CreateDbContextAsync(ct);
        return (await db.Machines.AsNoTracking()
                .GroupBy(machine => machine.CompanyUid)
                .Select(group => new
                {
                    group.Key,
                    Name = group.Max(machine => machine.CompanyName),
                    Machines = group.Count(),
                    Uncovered = group.Sum(machine => machine.Coverage == Coverage.None ? 1 : 0),
                    Source = group.Sum(machine => machine.Coverage == Coverage.None ? machine.SourceBytes : 0),
                    Backup = group.Sum(machine => machine.Coverage == Coverage.None ? machine.BackupBytes : 0),
                    Measured = group.Sum(machine => machine.Coverage == Coverage.None && machine.FullBytes != null ? 1 : 0),
                    Full = group.Sum(machine => machine.Coverage == Coverage.None ? machine.FullBytes ?? 0 : 0),
                    Daily = group.Sum(machine => machine.Coverage == Coverage.None ? machine.DailyBytes ?? 0 : 0),
                    Other = group.Sum(machine => machine.Coverage == Coverage.None && machine.FullBytes == null ? machine.SourceBytes : 0),
                })
                .ToListAsync(ct))
            .Select(row => new TenantSummary(row.Key, row.Name ?? "", row.Machines, row.Uncovered, row.Source, row.Backup, row.Measured, row.Full, row.Daily, row.Other))
            .OrderBy(tenant => tenant.CompanyName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static List<TenantOpportunity> Opportunities(IEnumerable<TenantSummary> tenants, AdvisorSettings settings)
    {
        var deals = settings.Deals.GroupBy(deal => deal.CompanyUid).ToDictionary(group => group.Key, group => group.Last());
        var prices = settings.Prices();
        return tenants.Where(tenant => tenant.Uncovered > 0).Select(tenant =>
        {
            var bytes = Sizing.Bytes(Workload.Of(tenant.FullBytes, tenant.DailyBytes, tenant.OtherSourceBytes, settings.Sizing), settings.Sizing);
            return new TenantOpportunity(tenant, bytes, prices.Monthly(settings.OfferEdition, bytes), deals.GetValueOrDefault(tenant.CompanyUid) ?? new Deal { CompanyUid = tenant.CompanyUid });
        }).ToList();
    }

    public async Task<List<VaultView>> VaultsAsync(AdvisorSettings settings, CancellationToken ct)
    {
        await using var db = await databases.CreateDbContextAsync(ct);
        var from = Text(Today.AddDays(-Forecast.Window));
        var samples = (await db.Samples.AsNoTracking().Where(sample => string.Compare(sample.Day, from) >= 0).ToListAsync(ct)).ToLookup(sample => sample.VaultUid);
        var prices = settings.Prices();
        var soon = Today.AddDays(RiskDays);
        return (await db.Vaults.AsNoTracking().ToListAsync(ct))
            .Select(vault =>
            {
                var percent = Alarms.VaultAlarmPublisher.PercentOf(vault);
                var trend = Forecast.Of(samples[vault.Uid].Select(sample => new UsageSample(Parse(sample.Day), sample.ConsumedBytes)).ToList(), vault.QuotaBytes);
                return new VaultView(vault, percent, trend, prices.Monthly(vault.Edition, vault.ConsumedBytes), percent >= settings.QuotaWarnPercent || trend?.FullOn <= soon);
            })
            .OrderByDescending(view => view.AtRisk).ThenBy(view => view.Vault.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<List<VaultSample>> HistoryAsync(Guid vaultUid, int days, CancellationToken ct)
    {
        await using var db = await databases.CreateDbContextAsync(ct);
        var from = Text(Today.AddDays(1 - days));
        return await db.Samples.AsNoTracking().Where(sample => sample.VaultUid == vaultUid && string.Compare(sample.Day, from) >= 0).OrderBy(sample => sample.Day).ToListAsync(ct);
    }

    /// <summary>Without machines: all of the tenant that have no second copy. Null when the tenant has none of those asked for.</summary>
    public async Task<SimulationResult?> SimulateAsync(Guid companyUid, IReadOnlyCollection<Guid>? machineUids, VaultEdition edition, int months, SizingProfile profile, PriceBook prices, CancellationToken ct)
    {
        await using var db = await databases.CreateDbContextAsync(ct);
        var tenant = await db.Machines.AsNoTracking().Where(machine => machine.CompanyUid == companyUid).ToListAsync(ct);
        var wanted = machineUids?.ToHashSet();
        var machines = tenant.Where(machine => wanted?.Contains(machine.Uid) ?? machine.Coverage == Coverage.None).OrderByDescending(machine => machine.SourceBytes).ThenBy(machine => machine.Name, StringComparer.OrdinalIgnoreCase).ToList();
        if (machines.Count == 0)
            return null;

        var source = machines.Sum(machine => machine.SourceBytes);
        var measured = machines.Where(machine => machine.FullBytes is not null).ToList();
        var workload = Workload.Of(measured.Sum(machine => machine.FullBytes ?? 0), measured.Sum(machine => machine.DailyBytes ?? 0), machines.Where(machine => machine.FullBytes is null).Sum(machine => machine.SourceBytes), profile);
        var rows = Enumerable.Range(0, months).Select(month =>
        {
            var bytes = Sizing.Bytes(workload, profile, month);
            return new SimulatedMonth(month + 1, bytes, prices.Monthly(edition, bytes));
        }).ToList();
        return new SimulationResult(machines[0].CompanyName, tenant.Count, machines, source, measured.Count, Sizing.Of(workload, profile), rows);
    }

    public static string Text(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static DateOnly Parse(string day) => DateOnly.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture);
}
