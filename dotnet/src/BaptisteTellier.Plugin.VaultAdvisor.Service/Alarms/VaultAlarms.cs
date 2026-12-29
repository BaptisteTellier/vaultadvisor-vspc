using BaptisteTellier.Plugin.VaultAdvisor.Settings;
using BaptisteTellier.Plugin.VaultAdvisor.Storage;
using Microsoft.EntityFrameworkCore;
using Veeam.VSPC.Plugin.SDK.Alarms;
using Veeam.VSPC.Plugin.SDK.Scoping;
using Veeam.VSPC.Plugin.SDK.Settings;

namespace BaptisteTellier.Plugin.VaultAdvisor.Alarms;

public sealed class VaultAlarms : IPluginAlarmTemplateSource
{
    /// <summary>Stable across versions: an activation refers to it.</summary>
    public const string QuotaTemplateId = "vaultadvisor.vault-quota";

    public const string QuotaName = "Storage vault is close to its quota";

    public IReadOnlyList<PluginAlarmTemplate> Build() =>
    [
        new PluginAlarmTemplate(
            TemplateId: QuotaTemplateId,
            Name: QuotaName,
            KnowledgeSummary: "A storage vault in Veeam Data Cloud Vault has used most of its quota.",
            KnowledgeCause: "The backups in the vault grew, or the quota is too small for the retention.",
            KnowledgeResolution: "Raise the quota of the vault, or shorten the retention of the jobs that write to it. The alarm resolves itself when the usage is below the limit again."),
    ];
}

/// <summary>One alarm for each vault above the limit, until it is below it again.</summary>
public sealed class VaultAlarmPublisher(IPluginAlarmReporter alarms, IDbContextFactory<AdvisorDbContext> databases, IPluginSettings<AdvisorSettings> settings, ILogger<VaultAlarmPublisher> logger)
{
    private const int CriticalPercent = 95;

    public async Task UpdateAsync(CancellationToken ct)
    {
        var current = settings.Get(PluginOwners.Provider);
        await using var db = await databases.CreateDbContextAsync(ct);
        foreach (var vault in await db.Vaults.ToListAsync(ct))
        {
            var percent = PercentOf(vault);
            if (!current.RaiseAlarms || percent is null || percent < current.QuotaWarnPercent)
            {
                await ResolveAsync(vault, "The usage is below the limit again.", ct);
                continue;
            }

            try
            {
                // The same id again updates the alarm, and it can become more severe.
                await alarms.ActivateAsync(
                    activationId: IdOf(vault),
                    templateId: VaultAlarms.QuotaTemplateId,
                    name: VaultAlarms.QuotaName,
                    severity: percent >= CriticalPercent ? PluginAlarmSeverity.Error : PluginAlarmSeverity.Warning,
                    description: $"The vault {vault.Name} has used {percent}% of its quota.",
                    objectId: vault.Uid.ToString(),
                    objectName: vault.Name,
                    objectType: "Storage vault",
                    organizationUid: vault.CompanyUid?.ToString(),
                    ct: ct);
                vault.AlarmRaised = true;
            }
            catch (Exception exception) when (!ct.IsCancellationRequested)
            {
                // The page shows the vault. A lost alarm must not turn the run into a failure.
                logger.LogWarning(exception, "The alarm of the vault {VaultUid} could not be raised.", vault.Uid);
            }
        }

        await db.SaveChangesAsync(ct);
    }

    public async Task ResolveAsync(VaultRecord vault, string comment, CancellationToken ct)
    {
        if (!vault.AlarmRaised)
            return;
        try
        {
            await alarms.ResolveAsync(IdOf(vault), comment: comment, ct);
            vault.AlarmRaised = false;
        }
        catch (Exception exception) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(exception, "The alarm of the vault {VaultUid} could not be resolved.", vault.Uid);
        }
    }

    public static int? PercentOf(VaultRecord vault) => vault.QuotaBytes is > 0 and var quota ? (int)Math.Floor(vault.ConsumedBytes * 100d / quota) : null;

    // VSPC drops an id that has a ':'.
    private static string IdOf(VaultRecord vault) => $"{VaultAlarms.QuotaTemplateId}.{vault.Uid:N}";
}
