using BaptisteTellier.Plugin.VaultAdvisor.Estimating;

namespace BaptisteTellier.Plugin.VaultAdvisor.Settings;

/// <summary>
/// What an administrator configures, and the state of each sales opportunity. The SDK keeps it under the data root of the
/// plugin, and VSPC exports it with its configuration backup. It holds no secret.
/// </summary>
public sealed class AdvisorSettings
{
    public bool ScheduleEnabled { get; set; } = true;

    public int IntervalHours { get; set; } = 24;

    public bool RaiseAlarms { get; set; } = true;

    /// <summary>The share of its quota at which a vault gets an alarm.</summary>
    public int QuotaWarnPercent { get; set; } = 80;

    public string Currency { get; set; } = "EUR";

    // Cents per TB and month. VSPC has no price, and zero means that nobody entered one.
    public long FoundationCost { get; set; }
    public long FoundationPrice { get; set; }
    public long AdvancedCost { get; set; }
    public long AdvancedPrice { get; set; }
    public long ArchiveCost { get; set; }
    public long ArchivePrice { get; set; }

    /// <summary>The edition that an estimate is made with.</summary>
    public VaultEdition OfferEdition { get; set; } = VaultEdition.Foundation;

    /// <summary>How the size of an off-site copy is estimated, unless the simulator says otherwise.</summary>
    public SizingProfile Sizing { get; set; } = new();

    /// <summary>The name of the provider on a proposal.</summary>
    public string ProviderName { get; set; } = "";

    public List<Deal> Deals { get; set; } = [];

    // The pages that have an entry in the Home menu of the portal. The menu of the plugin itself always has them all.
    public bool DashboardInPortalMenu { get; set; } = true;
    public bool OpportunitiesInPortalMenu { get; set; }
    public bool VaultsInPortalMenu { get; set; }
    public bool SimulatorInPortalMenu { get; set; }
    public bool SettingsInPortalMenu { get; set; }

    public PriceBook Prices() => new(Currency, new()
    {
        [VaultEdition.Foundation] = new Price(FoundationCost, FoundationPrice),
        [VaultEdition.Advanced] = new Price(AdvancedCost, AdvancedPrice),
        [VaultEdition.Archive] = new Price(ArchiveCost, ArchivePrice),
    });
}

/// <summary>Where the provider stands with a tenant. A tenant without one is to be contacted.</summary>
public sealed class Deal
{
    public Guid CompanyUid { get; set; }

    public DealStage Stage { get; set; }

    public string Note { get; set; } = "";

    public DateTimeOffset UpdatedAt { get; set; }

    public string UpdatedBy { get; set; } = "";
}

public enum DealStage
{
    ToContact,
    Proposed,
    Won,
    Refused,
}
