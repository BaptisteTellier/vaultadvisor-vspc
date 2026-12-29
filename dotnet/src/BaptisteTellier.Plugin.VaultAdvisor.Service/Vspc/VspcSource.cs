using BaptisteTellier.Plugin.VaultAdvisor.Estimating;
using BaptisteTellier.Plugin.VaultAdvisor.Storage;
using Veeam.AC.REST.Client;
using Veeam.AC.REST.Client.Models;
using Veeam.VSPC.Plugin.SDK.Vspc;

namespace BaptisteTellier.Plugin.VaultAdvisor.Vspc;

/// <summary>A backup repository. <c>ParentUid</c> is the scale-out repository that it is an extent of.</summary>
public sealed record SourceRepository(Guid Uid, Guid? ParentUid, bool IsVault, bool IsScaleOut);

/// <summary><c>OtherUid</c> is the id that the backup server has for a computer.</summary>
public sealed record SourceMachine(Guid Uid, Guid? OtherUid, MachineKind Kind, Guid ServerUid, Guid CompanyUid, string Name, long SourceBytes);

public enum BackupRole
{
    /// <summary>The backup of a job.</summary>
    Primary,

    /// <summary>The backup of a backup copy job.</summary>
    Copy,

    /// <summary>A replica, a tape or a backup that no job keeps up to date.</summary>
    Other,
}

public sealed record SourceBackup(Guid MachineUid, BackupRole Role, Guid RepositoryUid, bool OnScaleOut, long Bytes, long SourceBytes, DateTimeOffset? LatestAt);

/// <summary>The restore points of each machine, or null with the reason when VSPC did not give them all.</summary>
public sealed record PointListing(ILookup<Guid, ChainPoint>? Points, string Message);

public sealed record SourceVault(
    Guid Uid, string Name, string TenantName, Guid? CompanyUid, VaultEdition Edition, string Platform, string Location, long? QuotaBytes, bool QuotaEnforced, long ConsumedBytes, string SubscriptionStatus);

/// <summary>The vaults, or why there are none: <c>Vaults</c> is null when VSPC is not connected to Veeam Data Cloud Vault.</summary>
public sealed record VaultListing(IReadOnlyList<SourceVault>? Vaults, string Message);

public sealed record SourceSnapshot(
    IReadOnlyDictionary<Guid, string> Companies, IReadOnlyDictionary<Guid, string> Servers, IReadOnlyList<SourceRepository> Repositories, IReadOnlyList<SourceMachine> Machines, IReadOnlyList<SourceBackup> Backups);

/// <summary>Everything that the plugin reads from VSPC. It has no method that changes something there.</summary>
public interface IVspcSource
{
    Task<SourceSnapshot> ReadWorkloadsAsync(CancellationToken ct);

    /// <summary>The restore points of the last weeks. This is the longest read, and the plugin works without it.</summary>
    Task<PointListing> ReadPointsAsync(CancellationToken ct);

    Task<VaultListing> ReadVaultsAsync(CancellationToken ct);
}

public sealed class VspcSource(IVspcRestClient rest, IVspcCompanies companies, IVspcInfrastructure infrastructure, TimeProvider clock) : IVspcSource
{
    private const int MaxOrganizations = 50_000;
    private const int MaxMachines = 200_000;
    private const int MaxBackups = 600_000;

    /// <summary>About twenty minutes at the pace that VSPC allows.</summary>
    private const int MaxPoints = 300_000;

    /// <summary>A chain without periodic fulls has its full at the start, so this has to reach back over a usual retention.</summary>
    private const int PointDays = 45;

    /// <summary>VSPC answers 30 calls per minute for the protected workloads (the policy rare_by_user of its REST API).</summary>
    private static readonly TimeSpan Pace = TimeSpan.FromMilliseconds(2100);

    public async Task<SourceSnapshot> ReadWorkloadsAsync(CancellationToken ct)
    {
        // A list that is cut short would turn a protected machine into an opportunity, so it ends the run instead.
        var tenants = VspcListingSnapshot.RequireComplete(await companies.ListAsync(MaxOrganizations, ct), "companies");
        var servers = VspcListingSnapshot.RequireComplete(await infrastructure.ListBackupServersAsync(MaxOrganizations, ct), "backup servers");
        var repositories = await AllAsync<BackupRepository>("backup repositories", MaxMachines, TimeSpan.Zero, async (client, offset, limit, token) =>
            (await client.BackupServers.GetBackupRepositoriesAsync([BackupRepositoryExpand.BackupRepositoryInfo], offset: offset, limit: limit, cancellationToken: token)).Ok(), ct);
        var machines = await AllAsync<ProtectedVirtualMachine>("virtual machines", MaxMachines, Pace, async (client, offset, limit, token) =>
            (await client.ProtectedWorkloads.GetProtectedVirtualMachinesAsync(offset: offset, limit: limit, cancellationToken: token)).Ok(), ct);
        var machineBackups = await AllAsync<ProtectedVirtualMachineBackup>("backups of virtual machines", MaxBackups, Pace, async (client, offset, limit, token) =>
            (await client.ProtectedWorkloads.GetProtectedVirtualMachineBackupsAsync(offset: offset, limit: limit, cancellationToken: token)).Ok(), ct);
        var computers = await AllAsync<ProtectedComputerManagedByBackupServer>("computers", MaxMachines, Pace, async (client, offset, limit, token) =>
            (await client.ProtectedWorkloads.GetProtectedComputersManagedByBackupServerAsync(offset: offset, limit: limit, cancellationToken: token)).Ok(), ct);
        var computerBackups = await AllAsync<ProtectedComputerManagedByBackupServerBackup>("backups of computers", MaxBackups, Pace, async (client, offset, limit, token) =>
            (await client.ProtectedWorkloads.GetProtectedComputersManagedByBackupServerBackupsAsync(offset: offset, limit: limit, cancellationToken: token)).Ok(), ct);

        return new SourceSnapshot(
            tenants.GroupBy(tenant => tenant.InstanceUid).ToDictionary(group => group.Key, group => group.First().Name ?? ""),
            servers.GroupBy(server => server.InstanceUid).ToDictionary(group => group.Key, group => group.First().Name ?? ""),
            repositories.Select(ToSource).ToList(),
            [
                .. machines.Select(machine => new SourceMachine(
                    machine.InstanceUid, null, MachineKind.VirtualMachine, machine.BackupServerUid, machine.OrganizationUid, machine.Name ?? "", machine.UsedSourceSize is > 0 and var used ? used : machine.ProvisionedSourceSize)),
                .. computers.Select(computer => new SourceMachine(
                    computer.InstanceUid, computer.SourceInstanceUid, MachineKind.Computer, computer.BackupServerUid, computer.OrganizationUid, computer.Name ?? "", 0)),
            ],
            [
                .. machineBackups.Select(backup => new SourceBackup(
                    backup.VirtualMachineUid, RoleOf(backup.BackupType), backup.RepositoryUid, IsTier(backup.TargetLocationTier), backup.TotalRestorePointSize ?? 0, 0, backup.LatestRestorePointDate)),
                .. computerBackups.Select(backup => new SourceBackup(
                    backup.BackupAgentUid, backup.JobKind == ComputerProtectingJobKind.Copy ? BackupRole.Copy : BackupRole.Primary, backup.RepositoryUid, IsTier(backup.TargetLocationTier), backup.TotalRestorePointSize,
                    backup.UsedSourceSize is > 0 and var used ? used : backup.ProvisionedSourceSize, backup.LatestRestorePointDate)),
            ]);
    }

    public async Task<PointListing> ReadPointsAsync(CancellationToken ct)
    {
        List<FilterExpression> since = [new FilterExpression(FilterOperation.GreaterThan) { Property = "backupCreationTime", Value = clock.GetUtcNow().AddDays(-PointDays) }];
        var machines = await PagesAsync<ProtectedVirtualMachineBackupRestorePoint>(MaxPoints, Pace, async (client, offset, limit, token) =>
            (await client.ProtectedWorkloads.GetProtectedVirtualMachinesBackupRestorePointsAsync(since, offset: offset, limit: limit, cancellationToken: token)).Ok(), ct);
        var computers = await PagesAsync<ProtectedComputerManagedByBackupServerRestorePoint>(MaxPoints, Pace, async (client, offset, limit, token) =>
            (await client.ProtectedWorkloads.GetProtectedComputersManagedByBackupServerRestorePointsAsync(since, offset: offset, limit: limit, cancellationToken: token)).Ok(), ct);
        if (machines.Truncated || computers.Truncated)
            return new PointListing(null, "There are too many restore points to read, so the sizes are estimated from the source data.");

        // One file for several machines has the size of them all. Backup & Replication 13 writes one for each machine.
        var shared = machines.Items.Where(point => !string.IsNullOrEmpty(point.FilePath)).GroupBy(point => (point.BackupServerUid, point.FilePath))
            .Where(group => group.Select(point => point.VirtualMachineUid).Distinct().Skip(1).Any()).Select(group => group.Key).ToHashSet();
        return new PointListing(
            machines.Items
                .Where(point => point.BackupType == ProtectedVirtualMachineBackupType.Backup && point is { Size: not null, BackupCreationTime: not null } && !shared.Contains((point.BackupServerUid, point.FilePath)))
                .Select(point => (Machine: point.VirtualMachineUid, Point: new ChainPoint(point.BackupUid, point.BackupCreationTime!.Value, point.Size!.Value, KindOf(point.FilePath))))
                .Concat(computers.Items
                    .Where(point => point.BackupCreationTime is not null)
                    .Select(point => (Machine: point.BackupAgentUid, Point: new ChainPoint(point.BackupUid, point.BackupCreationTime!.Value, point.Size, PointKind.Unknown))))
                .ToLookup(item => item.Machine, item => item.Point),
            "");
    }

    public async Task<VaultListing> ReadVaultsAsync(CancellationToken ct)
    {
        var configuration = await rest.ExecuteAsync(async (client, token) => (await client.VDCVault.GetVdcVaultConfigurationAsync(cancellationToken: token)).Ok(), ct);
        if (configuration.Status is VdcVaultConfigurationStatus.NotConfigured)
            return new VaultListing(null, "VSPC is not connected to Veeam Data Cloud Vault.");

        var vaults = await rest.ExecuteAsync(async (client, token) => (await client.VDCVault.GetVdcStorageVaultsAsync(
            expand: [VdcStorageVaultExpand.VdcVaultTenant, VdcStorageVaultExpand.VdcVaultSubscription, VdcStorageVaultExpand.VdcVaultCountry, VdcStorageVaultExpand.VdcVaultDataCenter],
            cancellationToken: token)).Ok(), ct);
        return new VaultListing(
            vaults.Where(vault => vault.Status != VdcStorageVaultStatusReadonly.Deleting).Select(ToSource).ToList(),
            configuration.Status is VdcVaultConfigurationStatus.Warning or VdcVaultConfigurationStatus.Error ? $"VSPC reports a problem with Veeam Data Cloud Vault. {configuration.StatusMessage}".Trim() : "");
    }

    private async Task<IReadOnlyList<T>> AllAsync<T>(string what, int maxItems, TimeSpan pace, Func<RestClient, int, int, CancellationToken, Task<IReadOnlyList<T>>> page, CancellationToken ct) =>
        VspcListingSnapshot.RequireComplete(await PagesAsync(maxItems, pace, page, ct), what);

    private Task<VspcPage<T>> PagesAsync<T>(int maxItems, TimeSpan pace, Func<RestClient, int, int, CancellationToken, Task<IReadOnlyList<T>>> page, CancellationToken ct) =>
        rest.ReadAllPagesAsync<T>(
            async (client, offset, limit, token) =>
            {
                if (pace > TimeSpan.Zero)
                    await Task.Delay(pace, clock, token);
                return await page(client, offset, limit, token);
            },
            maxItems: maxItems,
            ct: ct);

    private static PointKind KindOf(string? file) => Path.GetExtension(file ?? "").ToLowerInvariant() switch
    {
        ".vbk" => PointKind.Full,
        ".vib" or ".vrb" => PointKind.Increment,
        _ => PointKind.Unknown,
    };

    private static SourceRepository ToSource(BackupRepository repository) => new(
        repository.InstanceUid,
        repository.Embedded?.ParentRepositoryUid,
        repository.Embedded?.Type is BackupRepositoryType.VeeamVault or BackupRepositoryType.VeeamVaultArchive or BackupRepositoryType.VeeamVaultExternal,
        repository.Embedded?.Type is BackupRepositoryType.ScaleOut);

    private static SourceVault ToSource(VdcStorageVault vault) => new(
        vault.InstanceUid,
        vault.Name ?? "",
        vault.Embedded?.Tenant?.Name ?? "",
        vault.Embedded?.Tenant?.OrganizationUid,
        // The type says archive even when VSPC did not give the subscription.
        vault.VaultType == VdcVaultType.Archive ? VaultEdition.Archive : vault.Embedded?.Subscription?.Edition switch
        {
            VdcVaultSubscriptionEdition.AdvancedCore or VdcVaultSubscriptionEdition.AdvancedNonCore => VaultEdition.Advanced,
            VdcVaultSubscriptionEdition.FoundationCore or VdcVaultSubscriptionEdition.FoundationNonCore => VaultEdition.Foundation,
            VdcVaultSubscriptionEdition.Archive => VaultEdition.Archive,
            _ => VaultEdition.Unknown,
        },
        vault.Platform switch { VdcVaultPlatform.Azure => "Azure", VdcVaultPlatform.Aws => "AWS", _ => "" },
        string.Join(", ", new[] { vault.Embedded?.Country?.Name, vault.Embedded?.DataCenter?.Name }.Where(name => !string.IsNullOrEmpty(name))),
        vault.StorageQuota,
        vault.QuotaEnforced,
        vault.ConsumedSpace,
        vault.Embedded?.Subscription?.Status switch
        {
            VdcVaultSubscriptionStatus.Active => "Active",
            VdcVaultSubscriptionStatus.Suspended => "Suspended",
            VdcVaultSubscriptionStatus.Terminated => "Terminated",
            _ => "",
        });

    private static BackupRole RoleOf(ProtectedVirtualMachineBackupType type) => type switch
    {
        ProtectedVirtualMachineBackupType.Backup => BackupRole.Primary,
        ProtectedVirtualMachineBackupType.BackupCopy => BackupRole.Copy,
        _ => BackupRole.Other,
    };

    private static bool IsTier(SobrRepositoryTier tier) => tier is SobrRepositoryTier.Performance or SobrRepositoryTier.Capacity or SobrRepositoryTier.Archive;
}
