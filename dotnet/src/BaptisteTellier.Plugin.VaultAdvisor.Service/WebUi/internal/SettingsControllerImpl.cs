using BaptisteTellier.Plugin.VaultAdvisor.Alarms;
using BaptisteTellier.Plugin.VaultAdvisor.Estimating;
using BaptisteTellier.Plugin.VaultAdvisor.Settings;
using Veeam.VSPC.Plugin.SDK.Audit;
using Veeam.VSPC.Plugin.SDK.Scoping;
using Veeam.VSPC.Plugin.SDK.Settings;
using Veeam.VSPC.Plugin.SDK.WebUi;
using Latest = BaptisteTellier.Plugin.VaultAdvisor.WebUi.Api.v_latest.Models;

namespace BaptisteTellier.Plugin.VaultAdvisor.WebUi.Api;

public sealed class SettingsControllerImpl(IPluginSettings<AdvisorSettings> settings, VaultAlarmPublisher alarms, IVspcAuditLog audit) : CVeeamControllerImplementationBase
{
    /// <summary>A million a TB and month, in cents: a slip of the keyboard and not a price.</summary>
    private const long MaxPrice = 100_000_000;

    public Task<VeeamActionResult<Latest.PluginSettings>> GetSettings() => Task.FromResult<VeeamActionResult<Latest.PluginSettings>>(ToDto(settings.Get(PluginOwners.Provider)));

    public async Task<VeeamActionResult<Latest.PluginSettings>> SaveSettings(Latest.PluginSettings body)
    {
        var currency = body.Currency?.Trim().ToUpperInvariant() ?? "";
        var provider = body.ProviderName?.Trim() ?? "";
        var sizing = DtoMap.ToDomain(body.Sizing);
        var offer = EnumMap.ToDomain(body.OfferEdition);
        var prices = (body.Prices ?? []).GroupBy(price => EnumMap.ToDomain(price.Edition)).ToDictionary(group => group.Key, group => new Price(group.Last().Cost, group.Last().Price));
        if (body.IntervalHours is < 1 or > 168)
            return BadRequest("The interval is between 1 and 168 hours.");
        if (body.QuotaWarnPercent is < 1 or > 100)
            return BadRequest("The limit of the quota is between 1 and 100 percent.");
        if (currency.Length != 3 || !currency.All(char.IsAsciiLetterUpper))
            return BadRequest("The currency is a code of three letters, such as EUR.");
        if (provider.Length > 100)
            return BadRequest("The name of the provider can have up to 100 characters.");
        if (offer is not (VaultEdition.Foundation or VaultEdition.Advanced))
            return BadRequest("Choose the Foundation or the Advanced edition for the estimates.");
        if (prices.Values.Any(price => price.Cost is < 0 or > MaxPrice || price.Sale is < 0 or > MaxPrice))
            return BadRequest("A price is between 0 and 1,000,000 per TB and month.");
        if (sizing.Problem() is { } problem)
            return BadRequest(problem);

        var (foundation, advanced, archive) = (prices.GetValueOrDefault(VaultEdition.Foundation), prices.GetValueOrDefault(VaultEdition.Advanced), prices.GetValueOrDefault(VaultEdition.Archive));
        var diff = new VspcAuditDiff();
        var saved = await settings.UpdateAsync(PluginOwners.Provider, changed =>
        {
            diff.Track("Scheduled reads", changed.ScheduleEnabled, body.ScheduleEnabled).Track("Hours between reads", changed.IntervalHours, body.IntervalHours)
                .Track("Raise alarms", changed.RaiseAlarms, body.RaiseAlarms).Track("Quota limit in percent", changed.QuotaWarnPercent, body.QuotaWarnPercent)
                .Track("Currency", changed.Currency, currency).Track("Provider name", changed.ProviderName, provider).Track("Edition of the estimates", $"{changed.OfferEdition}", $"{offer}")
                .Track("Prices", TextOf(changed.Prices()), TextOf(new PriceBook(currency, prices))).Track("Estimate", TextOf(changed.Sizing), TextOf(sizing));
            changed.ScheduleEnabled = body.ScheduleEnabled;
            changed.IntervalHours = body.IntervalHours;
            changed.RaiseAlarms = body.RaiseAlarms;
            changed.QuotaWarnPercent = body.QuotaWarnPercent;
            changed.Currency = currency;
            changed.ProviderName = provider;
            changed.OfferEdition = offer;
            changed.Sizing = sizing;
            (changed.FoundationCost, changed.FoundationPrice) = (foundation.Cost, foundation.Sale);
            (changed.AdvancedCost, changed.AdvancedPrice) = (advanced.Cost, advanced.Sale);
            (changed.ArchiveCost, changed.ArchivePrice) = (archive.Cost, archive.Sale);
        }, CancellationToken.None);
        if (diff.HasChanges)
            await audit.RecordAsync(diff.ToEvent("settings.changed", "Vault Advisor settings"));
        // Another limit, or alarms off, counts at once and not with the next read.
        await alarms.UpdateAsync(CancellationToken.None);
        return ToDto(saved);
    }

    public Task<VeeamActionResult<Latest.PortalMenu>> GetPortalMenu() => Task.FromResult<VeeamActionResult<Latest.PortalMenu>>(ToMenu(settings.Get(PluginOwners.Provider)));

    public async Task<VeeamActionResult<Latest.PortalMenu>> SavePortalMenu(Latest.PortalMenu body)
    {
        var diff = new VspcAuditDiff();
        var saved = await settings.UpdateAsync(PluginOwners.Provider, changed =>
        {
            diff.Track("Dashboard in the portal menu", changed.DashboardInPortalMenu, body.Dashboard).Track("Opportunities in the portal menu", changed.OpportunitiesInPortalMenu, body.Opportunities)
                .Track("Vaults in the portal menu", changed.VaultsInPortalMenu, body.Vaults).Track("Simulator in the portal menu", changed.SimulatorInPortalMenu, body.Simulator)
                .Track("Settings in the portal menu", changed.SettingsInPortalMenu, body.Settings);
            changed.DashboardInPortalMenu = body.Dashboard;
            changed.OpportunitiesInPortalMenu = body.Opportunities;
            changed.VaultsInPortalMenu = body.Vaults;
            changed.SimulatorInPortalMenu = body.Simulator;
            changed.SettingsInPortalMenu = body.Settings;
        }, CancellationToken.None);
        if (diff.HasChanges)
            await audit.RecordAsync(diff.ToEvent("settings.changed", "Vault Advisor settings"));
        return ToMenu(saved);
    }

    private static Latest.PluginSettings ToDto(AdvisorSettings current) => new(
        scheduleEnabled: current.ScheduleEnabled, intervalHours: current.IntervalHours, raiseAlarms: current.RaiseAlarms, quotaWarnPercent: current.QuotaWarnPercent, currency: current.Currency,
        prices: new[] { VaultEdition.Foundation, VaultEdition.Advanced, VaultEdition.Archive }.Select(edition => new Latest.EditionPrice(EnumMap.ToDto(edition), current.Prices().Of(edition).Cost, current.Prices().Of(edition).Sale)).ToList(),
        offerEdition: EnumMap.ToDto(current.OfferEdition), sizing: DtoMap.ToDto(current.Sizing), providerName: current.ProviderName);

    private static Latest.PortalMenu ToMenu(AdvisorSettings current) => new(
        dashboard: current.DashboardInPortalMenu, opportunities: current.OpportunitiesInPortalMenu, vaults: current.VaultsInPortalMenu, simulator: current.SimulatorInPortalMenu, settings: current.SettingsInPortalMenu);

    private static string TextOf(PriceBook prices) => string.Join(", ", new[] { VaultEdition.Foundation, VaultEdition.Advanced, VaultEdition.Archive }.Select(edition => FormattableString.Invariant($"{edition} {prices.Of(edition).Cost / 100m}/{prices.Of(edition).Sale / 100m}")));

    private static string TextOf(SizingProfile sizing) => FormattableString.Invariant(
        $"{sizing.RetentionDays} days, {sizing.Weekly} weekly, {sizing.Monthly} monthly, {sizing.Yearly} yearly, block generation {sizing.BlockGenerationDays} days, change {sizing.ChangePercent}%, reduction {sizing.ReductionPercent}%, growth {sizing.GrowthPercent}%");
}
