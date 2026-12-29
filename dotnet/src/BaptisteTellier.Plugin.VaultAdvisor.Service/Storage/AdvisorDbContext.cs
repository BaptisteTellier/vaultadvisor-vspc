using BaptisteTellier.Plugin.VaultAdvisor.Estimating;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Veeam.VSPC.Plugin.SDK.Data;

namespace BaptisteTellier.Plugin.VaultAdvisor.Storage;

public enum MachineKind
{
    VirtualMachine,
    Computer,
}

/// <summary>What stands for a second copy. In this order, the first that applies counts.</summary>
public enum Coverage
{
    Vault,
    BackupCopy,
    ScaleOut,
    None,
}

public sealed class MachineRecord
{
    public Guid Uid { get; set; }
    public MachineKind Kind { get; set; }
    public Guid CompanyUid { get; set; }

    /// <summary>Empty for a machine that belongs to the provider or a reseller, and to no company.</summary>
    public string CompanyName { get; set; } = "";
    public string ServerName { get; set; } = "";
    public string Name { get; set; } = "";
    public long SourceBytes { get; set; }

    /// <summary>The size of its backups, without the copies.</summary>
    public long BackupBytes { get; set; }
    public Coverage Coverage { get; set; }

    /// <summary>The last full and the increment of a day, from its restore points. Null when they do not tell enough.</summary>
    public long? FullBytes { get; set; }
    public long? DailyBytes { get; set; }
    public DateTimeOffset? LastBackupAt { get; set; }
}

public sealed class VaultRecord
{
    public Guid Uid { get; set; }
    public string Name { get; set; } = "";
    public string TenantName { get; set; } = "";
    public Guid? CompanyUid { get; set; }
    public string CompanyName { get; set; } = "";
    public VaultEdition Edition { get; set; }
    public string Platform { get; set; } = "";
    public string Location { get; set; } = "";
    public long? QuotaBytes { get; set; }
    public bool QuotaEnforced { get; set; }
    public long ConsumedBytes { get; set; }
    public string SubscriptionStatus { get; set; } = "";
    public bool AlarmRaised { get; set; }
}

/// <summary>What a vault held on a day. A later run of the same day replaces it.</summary>
public sealed class VaultSample
{
    public Guid VaultUid { get; set; }

    /// <summary>yyyy-MM-dd, in the time zone of the server.</summary>
    public string Day { get; set; } = "";
    public long ConsumedBytes { get; set; }
}

/// <summary>The last run. There is one row.</summary>
public sealed class CollectionRecord
{
    public const int OnlyId = 1;

    public int Id { get; set; } = OnlyId;
    public DateTimeOffset StartedAt { get; set; }

    /// <summary>When the data in the store was read. A run that fails leaves it as it is.</summary>
    public DateTimeOffset? DataAt { get; set; }
    public string Error { get; set; } = "";

    /// <summary>Whether VSPC is connected to Veeam Data Cloud Vault. Null until a run has asked.</summary>
    public bool? VaultConnected { get; set; }
    public string VaultMessage { get; set; } = "";

    /// <summary>Why no machine is measured, or empty.</summary>
    public string MeasureMessage { get; set; } = "";
}

public sealed class AdvisorDbContext(DbContextOptions<AdvisorDbContext> options) : DbContext(options)
{
    public DbSet<MachineRecord> Machines => Set<MachineRecord>();

    public DbSet<VaultRecord> Vaults => Set<VaultRecord>();

    public DbSet<VaultSample> Samples => Set<VaultSample>();

    public DbSet<CollectionRecord> Collections => Set<CollectionRecord>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder) => builder.UseUtcTextDateTimeOffset();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<MachineRecord>(entity =>
        {
            entity.ToTable("Machines");
            entity.HasKey(machine => machine.Uid);
            entity.Property(machine => machine.Kind).HasMaxLength(16).HasConversion(new ValueConverter<MachineKind, string>(value => StoredNames.Of(value), stored => StoredNames.Kind(stored)));
            entity.Property(machine => machine.Coverage).HasMaxLength(16).HasConversion(new ValueConverter<Coverage, string>(value => StoredNames.Of(value), stored => StoredNames.Coverage(stored)));
            entity.HasIndex(machine => new { machine.CompanyUid, machine.Coverage });
        });
        builder.Entity<VaultRecord>(entity =>
        {
            entity.ToTable("Vaults");
            entity.HasKey(vault => vault.Uid);
            entity.Property(vault => vault.Edition).HasMaxLength(16).HasConversion(new ValueConverter<VaultEdition, string>(value => StoredNames.Of(value), stored => StoredNames.Edition(stored)));
        });
        builder.Entity<VaultSample>(entity =>
        {
            entity.ToTable("VaultSamples");
            entity.HasKey(sample => new { sample.VaultUid, sample.Day });
            entity.Property(sample => sample.Day).HasMaxLength(10);
        });
        builder.Entity<CollectionRecord>(entity =>
        {
            entity.ToTable("Collection");
            entity.HasKey(collection => collection.Id);
            entity.Property(collection => collection.Id).ValueGeneratedNever();
        });
    }
}

/// <summary>The stored names. They do not follow a renamed member, and an unknown one fails loudly.</summary>
public static class StoredNames
{
    public static string Of(MachineKind value) => value switch
    {
        MachineKind.VirtualMachine => "vm",
        MachineKind.Computer => "computer",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, null),
    };

    public static MachineKind Kind(string stored) => stored switch
    {
        "vm" => MachineKind.VirtualMachine,
        "computer" => MachineKind.Computer,
        _ => throw new ArgumentOutOfRangeException(nameof(stored), stored, null),
    };

    public static string Of(Coverage value) => value switch
    {
        Storage.Coverage.Vault => "vault",
        Storage.Coverage.BackupCopy => "copy",
        Storage.Coverage.ScaleOut => "scaleout",
        Storage.Coverage.None => "none",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, null),
    };

    public static Coverage Coverage(string stored) => stored switch
    {
        "vault" => Storage.Coverage.Vault,
        "copy" => Storage.Coverage.BackupCopy,
        "scaleout" => Storage.Coverage.ScaleOut,
        "none" => Storage.Coverage.None,
        _ => throw new ArgumentOutOfRangeException(nameof(stored), stored, null),
    };

    public static string Of(VaultEdition value) => value switch
    {
        VaultEdition.Unknown => "unknown",
        VaultEdition.Foundation => "foundation",
        VaultEdition.Advanced => "advanced",
        VaultEdition.Archive => "archive",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, null),
    };

    public static VaultEdition Edition(string stored) => stored switch
    {
        "unknown" => VaultEdition.Unknown,
        "foundation" => VaultEdition.Foundation,
        "advanced" => VaultEdition.Advanced,
        "archive" => VaultEdition.Archive,
        _ => throw new ArgumentOutOfRangeException(nameof(stored), stored, null),
    };
}
