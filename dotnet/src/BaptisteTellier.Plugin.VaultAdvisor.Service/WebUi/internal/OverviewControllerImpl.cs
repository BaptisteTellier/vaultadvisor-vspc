using BaptisteTellier.Plugin.VaultAdvisor.Collecting;
using BaptisteTellier.Plugin.VaultAdvisor.Settings;
using BaptisteTellier.Plugin.VaultAdvisor.Storage;
using Microsoft.EntityFrameworkCore;
using Veeam.VSPC.Plugin.SDK.Scheduling;
using Veeam.VSPC.Plugin.SDK.Scoping;
using Veeam.VSPC.Plugin.SDK.Settings;
using Veeam.VSPC.Plugin.SDK.WebUi;
using Latest = BaptisteTellier.Plugin.VaultAdvisor.WebUi.Api.v_latest.Models;

namespace BaptisteTellier.Plugin.VaultAdvisor.WebUi.Api;

/// <summary>The dashboard. The policy of the host admits Portal Administrators only, who may see every tenant.</summary>
public sealed class OverviewControllerImpl(
    AdvisorQueries queries, IDbContextFactory<AdvisorDbContext> databases, IPluginSettings<AdvisorSettings> settings, IPluginJobTrigger jobs, IPluginJobStatusStore states) : CVeeamControllerImplementationBase
{
    private const int TopCount = 5;

    public async Task<VeeamActionResult<Latest.Overview>> GetOverview()
    {
        var current = settings.Get(PluginOwners.Provider);
        var tenants = await queries.TenantsAsync(RequestAborted);
        var opportunities = AdvisorQueries.Opportunities(tenants, current);
        var open = opportunities.Where(item => item.IsOpen).ToList();
        var vaults = await queries.VaultsAsync(current, RequestAborted);
        var offer = current.Prices().Of(current.OfferEdition);

        await using var db = await databases.CreateDbContextAsync(RequestAborted);
        var coverage = await db.Machines.GroupBy(machine => machine.Coverage).Select(group => new { group.Key, Count = group.Count() }).ToDictionaryAsync(row => row.Key, row => row.Count, RequestAborted);
        var run = await db.Collections.AsNoTracking().SingleOrDefaultAsync(RequestAborted);
        return new Latest.Overview(
            collection: DtoMap.ToDto(run, states.Get(nameof(CollectJob))?.IsRunning == true),
            currency: current.Currency,
            pricesSet: offer.Sale > 0,
            tenants: tenants.Count,
            tenantsUncovered: opportunities.Count,
            machines: tenants.Sum(tenant => tenant.Machines),
            machinesUncovered: tenants.Sum(tenant => tenant.Uncovered),
            coverage: new[] { Coverage.Vault, Coverage.BackupCopy, Coverage.ScaleOut, Coverage.None }.Select(kind => new Latest.CoverageCount(EnumMap.ToDto(kind), coverage.GetValueOrDefault(kind))).ToList(),
            openTenants: open.Count,
            openBytes: open.Sum(item => item.EstimatedBytes),
            openMonthlyCost: open.Sum(item => item.Monthly.Cost),
            openMonthlyPrice: open.Sum(item => item.Monthly.Sale),
            wonTenants: opportunities.Count(item => item.Deal.Stage == DealStage.Won),
            vaults: vaults.Count,
            vaultBytes: vaults.Sum(view => view.Vault.ConsumedBytes),
            vaultMonthlyCost: vaults.Sum(view => view.Monthly.Cost),
            vaultMonthlyPrice: vaults.Sum(view => view.Monthly.Sale),
            vaultsAtRisk: vaults.Where(view => view.AtRisk).Take(TopCount).Select(DtoMap.ToDto).ToList(),
            top: open.OrderByDescending(item => item.EstimatedBytes).Take(TopCount).Select(DtoMap.ToDto).ToList());
    }

    public Task<VeeamActionResult<Latest.OperationResult>> RefreshData()
    {
        if (states.Get(nameof(CollectJob))?.IsRunning == true)
            return Task.FromResult<VeeamActionResult<Latest.OperationResult>>(new Latest.OperationResult(true, "The data is being read already."));
        jobs.Start(nameof(CollectJob), PluginOwners.Provider);
        return Task.FromResult<VeeamActionResult<Latest.OperationResult>>(new Latest.OperationResult(true, "The data is being read from VSPC. This can take some minutes."));
    }
}
