using System.Globalization;
using BaptisteTellier.Plugin.VaultAdvisor.Alarms;
using BaptisteTellier.Plugin.VaultAdvisor.Estimating;
using BaptisteTellier.Plugin.VaultAdvisor.Settings;
using BaptisteTellier.Plugin.VaultAdvisor.Storage;
using BaptisteTellier.Plugin.VaultAdvisor.Vspc;
using Microsoft.EntityFrameworkCore;
using Veeam.VSPC.Plugin.SDK.Scheduling;
using Veeam.VSPC.Plugin.SDK.Scoping;
using Veeam.VSPC.Plugin.SDK.Settings;

namespace BaptisteTellier.Plugin.VaultAdvisor.Collecting;

/// <summary>Reads VSPC and replaces what is stored. The pages read the store only.</summary>
public sealed class Collector(IVspcSource source, IDbContextFactory<AdvisorDbContext> databases, VaultAlarmPublisher alarms, TimeProvider clock, ILogger<Collector> logger)
{
    public const int KeepSampleDays = 800;

    public async Task RunAsync(CancellationToken ct)
    {
        await RecordAsync(run => run.StartedAt = clock.GetUtcNow(), ct);
        try
        {
            await CollectAsync(ct);
        }
        catch (Exception exception) when (!ct.IsCancellationRequested)
        {
            logger.LogError(exception, "The data could not be read from VSPC.");
            await RecordAsync(run => run.Error = exception is NothingReadException ? exception.Message : "The data could not be read from VSPC. The plugin log has the details.", ct);
            throw;
        }
    }

    private async Task CollectAsync(CancellationToken ct)
    {
        var snapshot = await source.ReadWorkloadsAsync(ct);
        var machines = MachinesOf(snapshot);
        await using var db = await databases.CreateDbContextAsync(ct);
        // An empty list is also what a failed read looks like.
        if (machines.Count == 0 && await db.Machines.AnyAsync(ct))
            throw new NothingReadException("VSPC returned no protected machine, but there were some before. The data of the last run is kept.");

        PointListing points;
        try
        {
            points = await source.ReadPointsAsync(ct);
        }
        catch (Exception exception) when (!ct.IsCancellationRequested)
        {
            // Without them the sizes are estimated, and the pages say so.
            logger.LogWarning(exception, "The restore points could not be read from VSPC.");
            points = new PointListing(null, "The restore points could not be read from VSPC, so the sizes are estimated from the source data. The plugin log has the details.");
        }

        if (points.Points is { } read)
            Measure(machines, snapshot, read);

        VaultListing? vaults = null;
        try
        {
            vaults = await source.ReadVaultsAsync(ct);
        }
        catch (Exception exception) when (!ct.IsCancellationRequested)
        {
            // The opportunities do not need the vaults. Those of the last run stay.
            logger.LogWarning(exception, "The vaults could not be read from VSPC.");
        }

        await using (var transaction = await db.Database.BeginTransactionAsync(ct))
        {
            await db.Machines.ExecuteDeleteAsync(ct);
            foreach (var chunk in machines.Chunk(2000))
            {
                db.Machines.AddRange(chunk);
                await db.SaveChangesAsync(ct);
                db.ChangeTracker.Clear();
            }

            if (vaults?.Vaults is { } listed)
                await StoreAsync(db, listed, snapshot.Companies, ct);

            var run = await db.Collections.SingleAsync(ct);
            run.DataAt = clock.GetUtcNow();
            run.Error = "";
            run.MeasureMessage = points.Message;
            run.VaultConnected = vaults is null ? run.VaultConnected : vaults.Vaults is not null;
            run.VaultMessage = vaults?.Message ?? "The vaults could not be read from VSPC. The plugin log has the details.";
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }

        await alarms.UpdateAsync(ct);
    }

    public static List<MachineRecord> MachinesOf(SourceSnapshot snapshot)
    {
        var rule = new CoverageRule(snapshot.Repositories);
        var backups = snapshot.Backups.ToLookup(backup => backup.MachineUid);
        var records = new List<MachineRecord>();
        foreach (var machine in snapshot.Machines.DistinctBy(machine => machine.Uid))
        {
            var own = backups[machine.Uid].ToList();
            // VSPC links the backup of a computer by "the UID of the agent", and a computer has two ids.
            if (own.Count == 0 && machine.OtherUid is { } other)
                own = backups[other].ToList();
            if (rule.Of(own) is not { } coverage)
                continue;

            var primary = own.Where(backup => backup.Role == BackupRole.Primary).ToList();
            records.Add(new MachineRecord
            {
                Uid = machine.Uid,
                Kind = machine.Kind,
                CompanyUid = machine.CompanyUid,
                CompanyName = snapshot.Companies.GetValueOrDefault(machine.CompanyUid) ?? "",
                ServerName = snapshot.Servers.GetValueOrDefault(machine.ServerUid) ?? "",
                Name = machine.Name,
                SourceBytes = machine.SourceBytes > 0 ? machine.SourceBytes : own.Max(backup => backup.SourceBytes),
                BackupBytes = primary.Sum(backup => backup.Bytes),
                Coverage = coverage,
                LastBackupAt = own.Where(backup => backup.Role != BackupRole.Other).Max(backup => backup.LatestAt),
            });
        }

        return records;
    }

    public static void Measure(IReadOnlyCollection<MachineRecord> machines, SourceSnapshot snapshot, ILookup<Guid, ChainPoint> points)
    {
        var others = snapshot.Machines.DistinctBy(machine => machine.Uid).ToDictionary(machine => machine.Uid, machine => machine.OtherUid);
        foreach (var machine in machines)
        {
            var own = points[machine.Uid].ToList();
            if (own.Count == 0 && others.GetValueOrDefault(machine.Uid) is { } other)
                own = points[other].ToList();
            if (ChainMeasure.Of(own, machine.SourceBytes) is { } measured)
                (machine.FullBytes, machine.DailyBytes) = (measured.Full, measured.Daily);
        }
    }

    private async Task StoreAsync(AdvisorDbContext db, IReadOnlyList<SourceVault> listed, IReadOnlyDictionary<Guid, string> companies, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        var day = Text(today);
        var stored = await db.Vaults.ToDictionaryAsync(vault => vault.Uid, ct);
        var samples = await db.Samples.Where(sample => sample.Day == day).ToDictionaryAsync(sample => sample.VaultUid, ct);
        foreach (var vault in listed.DistinctBy(vault => vault.Uid))
        {
            if (!stored.Remove(vault.Uid, out var record))
                db.Vaults.Add(record = new VaultRecord { Uid = vault.Uid });
            record.Name = vault.Name;
            record.TenantName = vault.TenantName;
            record.CompanyUid = vault.CompanyUid;
            record.CompanyName = vault.CompanyUid is { } company ? companies.GetValueOrDefault(company) ?? "" : "";
            record.Edition = vault.Edition;
            record.Platform = vault.Platform;
            record.Location = vault.Location;
            record.QuotaBytes = vault.QuotaBytes;
            record.QuotaEnforced = vault.QuotaEnforced;
            record.ConsumedBytes = vault.ConsumedBytes;
            record.SubscriptionStatus = vault.SubscriptionStatus;

            if (samples.TryGetValue(vault.Uid, out var sample))
                sample.ConsumedBytes = vault.ConsumedBytes;
            else
                db.Samples.Add(new VaultSample { VaultUid = vault.Uid, Day = day, ConsumedBytes = vault.ConsumedBytes });
        }

        // An empty answer proves nothing, so it removes nothing.
        if (listed.Count > 0)
        {
            foreach (var gone in stored.Values)
            {
                await alarms.ResolveAsync(gone, "The vault no longer exists.", ct);
                db.Vaults.Remove(gone);
            }
        }

        await db.SaveChangesAsync(ct);
        var cutoff = Text(today.AddDays(-KeepSampleDays));
        await db.Samples.Where(sample => string.Compare(sample.Day, cutoff) < 0).ExecuteDeleteAsync(ct);
    }

    private async Task RecordAsync(Action<CollectionRecord> change, CancellationToken ct)
    {
        await using var db = await databases.CreateDbContextAsync(ct);
        var run = await db.Collections.SingleOrDefaultAsync(ct);
        if (run is null)
            db.Collections.Add(run = new CollectionRecord());
        change(run);
        await db.SaveChangesAsync(ct);
    }

    private static string Text(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private sealed class NothingReadException(string message) : Exception(message);
}

/// <summary>Looks every few minutes whether the data is due. An administrator can ask for it at any time.</summary>
public sealed class CollectJob(Collector collector, IDbContextFactory<AdvisorDbContext> databases, IPluginSettings<AdvisorSettings> settings, TimeProvider clock) : IPluginJob
{
    private static readonly TimeSpan RetryAfterFailure = TimeSpan.FromMinutes(30);

    public async Task RunAsync(CancellationToken ct)
    {
        if (!PluginJobTarget.IsRequestedFor(PluginOwners.Provider))
        {
            var current = settings.Get(PluginOwners.Provider);
            await using var db = await databases.CreateDbContextAsync(ct);
            if (!current.ScheduleEnabled || !IsDue(await db.Collections.AsNoTracking().SingleOrDefaultAsync(ct), current.IntervalHours, clock.GetUtcNow()))
                return;
        }

        await collector.RunAsync(ct);
    }

    public static bool IsDue(CollectionRecord? last, int intervalHours, DateTimeOffset now)
    {
        if (last is null)
            return true;
        // A run that was interrupted has no error, and its data is older than its start.
        var succeeded = last.Error.Length == 0 && last.DataAt >= last.StartedAt;
        return now - last.StartedAt >= (succeeded ? TimeSpan.FromHours(intervalHours) : RetryAfterFailure) - TimeSpan.FromMinutes(1);
    }
}
