using BaptisteTellier.Plugin.VaultAdvisor.Estimating;
using BaptisteTellier.Plugin.VaultAdvisor.Reports;
using BaptisteTellier.Plugin.VaultAdvisor.Settings;
using BaptisteTellier.Plugin.VaultAdvisor.Storage;
using Veeam.VSPC.Plugin.SDK.Audit;
using Veeam.VSPC.Plugin.SDK.Scoping;
using Veeam.VSPC.Plugin.SDK.Settings;
using Veeam.VSPC.Plugin.SDK.WebUi;
using Latest = BaptisteTellier.Plugin.VaultAdvisor.WebUi.Api.v_latest.Models;

namespace BaptisteTellier.Plugin.VaultAdvisor.WebUi.Api;

public sealed class SimulatorControllerImpl(AdvisorQueries queries, IPluginSettings<AdvisorSettings> settings, IVspcAuditLog audit) : CVeeamControllerImplementationBase
{
    private const int MaxMonths = 60;

    private const string NoMachines = "This tenant has no machine to estimate. Choose machines, or a tenant with machines that have no second copy.";

    public async Task<VeeamActionResult<Latest.Simulation>> Simulate(Latest.SimulationRequest body)
    {
        if (ProblemOf(body) is { } problem)
            return BadRequest(problem);
        var current = settings.Get(PluginOwners.Provider);
        if (await RunAsync(body, current) is not { } result)
            return BadRequest(NoMachines);
        return new Latest.Simulation(
            machines: result.Machines.Count,
            sourceBytes: result.SourceBytes,
            measured: result.Measured,
            parts: new Latest.CopyParts(full: Rounded(result.Parts.Full), daily: Rounded(result.Parts.Daily), longer: Rounded(result.Parts.Longer), immutability: Rounded(result.Parts.Immutability)),
            months: result.Months.Select(month => new Latest.SimulationMonth(month.Month, month.Bytes, month.Price.Cost, month.Price.Sale)).ToList(),
            totalCost: result.Months.Sum(month => month.Price.Cost),
            totalPrice: result.Months.Sum(month => month.Price.Sale),
            currency: current.Currency,
            pricesSet: current.Prices().Of(EnumMap.ToDomain(body.Edition)).Sale > 0);
    }

    public async Task<VeeamActionResult<Latest.ExportFile>> CreateProposal(Latest.ProposalRequest body)
    {
        if (ProblemOf(body.Simulation) is { } problem)
            return BadRequest(problem);
        var current = settings.Get(PluginOwners.Provider);
        var edition = EnumMap.ToDomain(body.Simulation.Edition);
        if (current.Prices().Of(edition).Sale == 0)
            return BadRequest("Enter the sale price of this edition in the settings first. A proposal without a price would say that the storage is free.");
        if (await RunAsync(body.Simulation, current) is not { } result)
            return BadRequest(NoMachines);

        var file = Proposal.Create(
            new Proposal.Content(
                current.ProviderName, result.CompanyName, queries.Today, result.TenantMachines, result.Machines.Select(machine => (machine.Name, machine.SourceBytes)).ToList(), result.Measured, edition, DtoMap.ToDomain(body.Simulation.Profile),
                result.Months.Select(month => new Proposal.Month(month.Month, month.Bytes, month.Price.Sale)).ToList(), current.Currency),
            EnumMap.ToDomain(body.Language));
        await audit.RecordAsync(new VspcAuditEvent("proposal.created", $"Created a Vault proposal for {(result.CompanyName.Length > 0 ? result.CompanyName : "machines without a company")}.")
        { OrganizationUid = result.CompanyName.Length > 0 ? body.Simulation.CompanyUid : null });
        return new Latest.ExportFile($"vault-proposal-{FileName(result.CompanyName)}-{AdvisorQueries.Text(queries.Today)}.pdf", "application/pdf", Convert.ToBase64String(file));
    }

    private Task<SimulationResult?> RunAsync(Latest.SimulationRequest body, AdvisorSettings current) =>
        // The API gives an empty list for one that is not there.
        queries.SimulateAsync(body.CompanyUid, body.MachineUids is { Count: > 0 } chosen ? chosen : null, EnumMap.ToDomain(body.Edition), body.Months, DtoMap.ToDomain(body.Profile), current.Prices(), RequestAborted);

    private static string? ProblemOf(Latest.SimulationRequest body) =>
        body.Months is < 1 or > MaxMonths ? $"Choose between 1 and {MaxMonths} months."
        : EnumMap.ToDomain(body.Edition) is not (VaultEdition.Foundation or VaultEdition.Advanced) ? "Choose the Foundation or the Advanced edition."
        : DtoMap.ToDomain(body.Profile).Problem();

    private static long Rounded(double bytes) => (long)Math.Round(bytes);

    private static string FileName(string company)
    {
        var name = new string(company.Where(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_').Take(60).ToArray());
        return name.Length > 0 ? name : "tenant";
    }
}
