using BaptisteTellier.Plugin.VaultAdvisor.Storage;
using Microsoft.EntityFrameworkCore;
using Veeam.VSPC.Plugin.SDK.Query;
using Veeam.VSPC.Plugin.SDK.WebUi;
using Latest = BaptisteTellier.Plugin.VaultAdvisor.WebUi.Api.v_latest.Models;

namespace BaptisteTellier.Plugin.VaultAdvisor.WebUi.Api;

public sealed class TenantsControllerImpl(AdvisorQueries queries, IDbContextFactory<AdvisorDbContext> databases) : CVeeamControllerImplementationBase
{
    public async Task<VeeamActionResult<Latest.TenantList>> GetTenants() =>
        new Latest.TenantList((await queries.TenantsAsync(RequestAborted)).Select(tenant => new Latest.Tenant(tenant.CompanyUid, tenant.CompanyName, tenant.Machines, tenant.Uncovered)).ToList());

    public async Task<VeeamActionResult<Latest.MachinePage>> GetMachines(Latest.MachinePageRequest body)
    {
        await using var db = await databases.CreateDbContextAsync(RequestAborted);
        var filtered = db.Machines.AsNoTracking().Where(machine => machine.CompanyUid == body.CompanyUid);
        if (body.OnlyUncovered == true)
            filtered = filtered.Where(machine => machine.Coverage == Coverage.None);
        var paging = PluginGridPage.ToQuery(body.Offset, body.Limit);
        var total = await filtered.CountAsync(RequestAborted);
        var rows = await filtered.OrderByDescending(machine => machine.SourceBytes).ThenBy(machine => machine.Uid).Skip(paging.EffectiveOffset).Take(paging.EffectiveLimit).ToListAsync(RequestAborted);
        return new Latest.MachinePage(
            items: rows.Select(machine => new Latest.Machine(
                uid: machine.Uid, kind: EnumMap.ToDto(machine.Kind), name: machine.Name, serverName: machine.ServerName, sourceBytes: machine.SourceBytes, backupBytes: machine.BackupBytes, coverage: EnumMap.ToDto(machine.Coverage),
                lastBackupAt: machine.LastBackupAt?.UtcDateTime,
                fullBytes: machine.FullBytes,
                dailyBytes: machine.DailyBytes)).ToList(),
            paging: new Latest.PagingInfo(total, paging.EffectiveOffset, paging.EffectiveLimit));
    }
}
