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

public sealed class VaultsControllerImpl(AdvisorQueries queries, IDbContextFactory<AdvisorDbContext> databases, IPluginSettings<AdvisorSettings> settings, IPluginJobStatusStore states) : CVeeamControllerImplementationBase
{
    public async Task<VeeamActionResult<Latest.StorageVaultList>> GetVaults()
    {
        var current = settings.Get(PluginOwners.Provider);
        await using var db = await databases.CreateDbContextAsync(RequestAborted);
        return new Latest.StorageVaultList(
            items: (await queries.VaultsAsync(current, RequestAborted)).Select(DtoMap.ToDto).ToList(),
            currency: current.Currency,
            collection: DtoMap.ToDto(await db.Collections.AsNoTracking().SingleOrDefaultAsync(RequestAborted), states.Get(nameof(CollectJob))?.IsRunning == true));
    }

    public async Task<VeeamActionResult<Latest.VaultHistory>> GetVaultHistory(Latest.VaultHistoryRequest body)
    {
        if (body.Days is < 1 or > Collector.KeepSampleDays)
            return BadRequest($"Choose between 1 and {Collector.KeepSampleDays} days.");
        return new Latest.VaultHistory((await queries.HistoryAsync(body.VaultUid, body.Days, RequestAborted)).Select(sample => new Latest.VaultPoint(sample.Day, sample.ConsumedBytes)).ToList());
    }
}
