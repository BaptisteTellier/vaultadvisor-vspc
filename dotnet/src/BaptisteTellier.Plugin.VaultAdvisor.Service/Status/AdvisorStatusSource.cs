using BaptisteTellier.Plugin.VaultAdvisor.Collecting;
using BaptisteTellier.Plugin.VaultAdvisor.Settings;
using Veeam.VSPC.Plugin.SDK.Scheduling;
using Veeam.VSPC.Plugin.SDK.Scoping;
using Veeam.VSPC.Plugin.SDK.Settings;
using Veeam.VSPC.Plugin.SDK.Status;

namespace BaptisteTellier.Plugin.VaultAdvisor.Status;

/// <summary>The state on the plugin card. It reads local state only, because VSPC asks every five seconds.</summary>
public sealed class AdvisorStatusSource(IPluginSettings<AdvisorSettings> settings, IPluginJobStatusStore jobs) : IPluginStatusSource
{
    public const string CollectFailedCode = "vaultadvisor.collect-failed";

    public ValueTask<PluginStatusReport> GetStatusAsync(CancellationToken ct = default)
    {
        if (jobs.Get(nameof(CollectJob)) is { LastError: { Length: > 0 } error } job)
        {
            return ValueTask.FromResult(new PluginStatusReport(
                PluginConfigurationStatus.ConfiguredWithIssues, "The data could not be read from VSPC.", [new PluginStatusIssue(CollectFailedCode, error, PluginIssueLevel.Error, job.LastRunAt)]));
        }

        var current = settings.Get(PluginOwners.Provider);
        return ValueTask.FromResult(PluginStatusReport.Configured(current.ScheduleEnabled ? $"The data is read every {current.IntervalHours} hour(s)." : "The data is read on demand. The schedule is off."));
    }
}
