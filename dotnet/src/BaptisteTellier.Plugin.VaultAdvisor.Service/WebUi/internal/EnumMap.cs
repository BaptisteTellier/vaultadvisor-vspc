using BaptisteTellier.Plugin.VaultAdvisor.Estimating;
using BaptisteTellier.Plugin.VaultAdvisor.Reports;
using BaptisteTellier.Plugin.VaultAdvisor.Settings;
using BaptisteTellier.Plugin.VaultAdvisor.Storage;
using Latest = BaptisteTellier.Plugin.VaultAdvisor.WebUi.Api.v_latest.Models;

namespace BaptisteTellier.Plugin.VaultAdvisor.WebUi.Api;

internal static class EnumMap
{
    public static Latest.VaultEdition ToDto(VaultEdition value) => value switch
    {
        VaultEdition.Unknown => Latest.VaultEdition.Unknown,
        VaultEdition.Foundation => Latest.VaultEdition.Foundation,
        VaultEdition.Advanced => Latest.VaultEdition.Advanced,
        VaultEdition.Archive => Latest.VaultEdition.Archive,
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, null),
    };

    public static VaultEdition ToDomain(Latest.VaultEdition value) => value switch
    {
        Latest.VaultEdition.Unknown => VaultEdition.Unknown,
        Latest.VaultEdition.Foundation => VaultEdition.Foundation,
        Latest.VaultEdition.Advanced => VaultEdition.Advanced,
        Latest.VaultEdition.Archive => VaultEdition.Archive,
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, null),
    };

    public static Latest.DealStage ToDto(DealStage value) => value switch
    {
        DealStage.ToContact => Latest.DealStage.ToContact,
        DealStage.Proposed => Latest.DealStage.Proposed,
        DealStage.Won => Latest.DealStage.Won,
        DealStage.Refused => Latest.DealStage.Refused,
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, null),
    };

    public static DealStage ToDomain(Latest.DealStage value) => value switch
    {
        Latest.DealStage.ToContact => DealStage.ToContact,
        Latest.DealStage.Proposed => DealStage.Proposed,
        Latest.DealStage.Won => DealStage.Won,
        Latest.DealStage.Refused => DealStage.Refused,
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, null),
    };

    public static Latest.Coverage ToDto(Coverage value) => value switch
    {
        Coverage.Vault => Latest.Coverage.Vault,
        Coverage.BackupCopy => Latest.Coverage.BackupCopy,
        Coverage.ScaleOut => Latest.Coverage.ScaleOut,
        Coverage.None => Latest.Coverage.None,
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, null),
    };

    public static Latest.MachineKind ToDto(MachineKind value) => value switch
    {
        MachineKind.VirtualMachine => Latest.MachineKind.VirtualMachine,
        MachineKind.Computer => Latest.MachineKind.Computer,
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, null),
    };

    public static ProposalLanguage ToDomain(Latest.ProposalLanguage value) => value switch
    {
        Latest.ProposalLanguage.English => ProposalLanguage.English,
        Latest.ProposalLanguage.French => ProposalLanguage.French,
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, null),
    };
}

/// <summary>The parts that more than one controller answers with.</summary>
internal static class DtoMap
{
    public static Latest.CollectionState ToDto(CollectionRecord? run, bool running) =>
        new(running: running, error: run?.Error ?? "", vaultMessage: run?.VaultMessage ?? "", measureMessage: run?.MeasureMessage ?? "", dataAt: run?.DataAt?.UtcDateTime, vaultConnected: run?.VaultConnected);

    public static Latest.Opportunity ToDto(TenantOpportunity item) => new(
        companyUid: item.Tenant.CompanyUid,
        companyName: item.Tenant.CompanyName,
        machines: item.Tenant.Machines,
        uncovered: item.Tenant.Uncovered,
        sourceBytes: item.Tenant.SourceBytes,
        backupBytes: item.Tenant.BackupBytes,
        measured: item.Tenant.Measured,
        estimatedBytes: item.EstimatedBytes,
        monthlyCost: item.Monthly.Cost,
        monthlyPrice: item.Monthly.Sale,
        stage: EnumMap.ToDto(item.Deal.Stage),
        note: item.Deal.Note,
        updatedBy: item.Deal.UpdatedBy,
        // A tenant without a stored deal has the default one, which nobody saved.
        updatedAt: item.Deal.UpdatedAt == default ? null : item.Deal.UpdatedAt.UtcDateTime);

    public static Latest.StorageVault ToDto(VaultView view) => new(
        uid: view.Vault.Uid,
        name: view.Vault.Name,
        tenantName: view.Vault.TenantName,
        companyName: view.Vault.CompanyName,
        edition: EnumMap.ToDto(view.Vault.Edition),
        platform: view.Vault.Platform,
        location: view.Vault.Location,
        quotaEnforced: view.Vault.QuotaEnforced,
        consumedBytes: view.Vault.ConsumedBytes,
        subscriptionStatus: view.Vault.SubscriptionStatus,
        monthlyCost: view.Monthly.Cost,
        monthlyPrice: view.Monthly.Sale,
        atRisk: view.AtRisk,
        quotaBytes: view.Vault.QuotaBytes,
        usedPercent: view.UsedPercent,
        bytesPerDay: view.Trend?.BytesPerDay,
        fullOn: view.Trend?.FullOn is { } day ? AdvisorQueries.Text(day) : null);

    public static Latest.SizingProfile ToDto(SizingProfile profile) => new(
        retentionDays: profile.RetentionDays, weekly: profile.Weekly, monthly: profile.Monthly, yearly: profile.Yearly, blockGenerationDays: profile.BlockGenerationDays,
        changePercent: profile.ChangePercent, reductionPercent: profile.ReductionPercent, growthPercent: profile.GrowthPercent);

    public static SizingProfile ToDomain(Latest.SizingProfile profile) => new()
    {
        RetentionDays = profile.RetentionDays, Weekly = profile.Weekly, Monthly = profile.Monthly, Yearly = profile.Yearly, BlockGenerationDays = profile.BlockGenerationDays,
        ChangePercent = profile.ChangePercent, ReductionPercent = profile.ReductionPercent, GrowthPercent = profile.GrowthPercent,
    };
}
