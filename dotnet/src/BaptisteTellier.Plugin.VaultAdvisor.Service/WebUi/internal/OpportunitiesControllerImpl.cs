using BaptisteTellier.Plugin.VaultAdvisor.Settings;
using BaptisteTellier.Plugin.VaultAdvisor.Storage;
using Veeam.VSPC.Plugin.SDK.Audit;
using Veeam.VSPC.Plugin.SDK.Auth;
using Veeam.VSPC.Plugin.SDK.Query;
using Veeam.VSPC.Plugin.SDK.Scoping;
using Veeam.VSPC.Plugin.SDK.Settings;
using Veeam.VSPC.Plugin.SDK.WebUi;
using Latest = BaptisteTellier.Plugin.VaultAdvisor.WebUi.Api.v_latest.Models;

namespace BaptisteTellier.Plugin.VaultAdvisor.WebUi.Api;

public sealed class OpportunitiesControllerImpl(AdvisorQueries queries, IPluginSettings<AdvisorSettings> settings, IVspcAuditLog audit, IVspcUserContextAccessor users, TimeProvider clock) : CVeeamControllerImplementationBase
{
    private const int MaxNote = 1000;

    public async Task<VeeamActionResult<Latest.OpportunityPage>> GetOpportunities(Latest.OpportunityPageRequest body)
    {
        var current = settings.Get(PluginOwners.Provider);
        var search = body.Search?.Trim() ?? "";
        var stages = (body.Stages ?? []).Select(EnumMap.ToDomain).ToHashSet();
        // One row per tenant: they fit in memory, and the estimate is not in the store.
        var items = AdvisorQueries.Opportunities(await queries.TenantsAsync(RequestAborted), current)
            .Where(item => search.Length == 0 || item.Tenant.CompanyName.Contains(search, StringComparison.OrdinalIgnoreCase))
            .Where(item => stages.Count == 0 || stages.Contains(item.Deal.Stage));
        var descending = body.SortDescending ?? true;
        items = body.SortBy switch
        {
            Latest.OpportunitySort.CompanyName => Sorted(items, item => item.Tenant.CompanyName, descending, StringComparer.OrdinalIgnoreCase),
            Latest.OpportunitySort.Uncovered => Sorted(items, item => item.Tenant.Uncovered, descending),
            // The price follows the size, and without prices it is zero for all.
            _ => Sorted(items, item => item.EstimatedBytes, descending),
        };

        var all = items.ToList();
        var paging = PluginGridPage.ToQuery(body.Offset, body.Limit);
        return new Latest.OpportunityPage(
            items: all.Skip(paging.EffectiveOffset).Take(paging.EffectiveLimit).Select(DtoMap.ToDto).ToList(),
            paging: new Latest.PagingInfo(all.Count, paging.EffectiveOffset, paging.EffectiveLimit),
            currency: current.Currency);
    }

    public async Task<VeeamActionResult<Latest.OperationResult>> SaveDeal(Latest.DealUpdate body)
    {
        var note = body.Note?.Trim() ?? "";
        if (note.Length > MaxNote)
            return BadRequest($"The note can have up to {MaxNote} characters.");
        if ((await queries.TenantsAsync(RequestAborted)).Find(item => item.CompanyUid == body.CompanyUid) is not { } tenant)
            return NotFound("There is no such tenant.");

        var stage = EnumMap.ToDomain(body.Stage);
        var before = "";
        await settings.UpdateAsync(PluginOwners.Provider, changed =>
        {
            var deal = changed.Deals.Find(item => item.CompanyUid == body.CompanyUid);
            if (deal is null)
                changed.Deals.Add(deal = new Deal { CompanyUid = body.CompanyUid });
            before = $"{deal.Stage}";
            deal.Stage = stage;
            deal.Note = note;
            deal.UpdatedAt = clock.GetUtcNow();
            deal.UpdatedBy = users.Current?.UserName ?? "";
        }, CancellationToken.None);
        await audit.RecordAsync(new VspcAuditEvent("opportunity.changed", $"Changed the Vault opportunity of {tenant.CompanyName}.") { OrganizationUid = tenant.CompanyName.Length > 0 ? tenant.CompanyUid : null }
            .Changed("Stage", before, $"{stage}"));
        return new Latest.OperationResult(true, "The opportunity was saved.");
    }

    private static IEnumerable<TenantOpportunity> Sorted<TKey>(IEnumerable<TenantOpportunity> items, Func<TenantOpportunity, TKey> key, bool descending, IComparer<TKey>? comparer = null) =>
        (descending ? items.OrderByDescending(key, comparer) : items.OrderBy(key, comparer)).ThenBy(item => item.Tenant.CompanyName, StringComparer.OrdinalIgnoreCase).ThenBy(item => item.Tenant.CompanyUid);
}
