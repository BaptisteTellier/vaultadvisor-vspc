using BaptisteTellier.Plugin.VaultAdvisor.Storage;
using BaptisteTellier.Plugin.VaultAdvisor.Vspc;

namespace BaptisteTellier.Plugin.VaultAdvisor.Collecting;

/// <summary>
/// Which machine has a second copy: one that a backup copy job copies, or whose backup is on a scale-out repository, or in Veeam
/// Data Cloud Vault. VSPC does not tell where a repository stands, so this is about the way the data is kept and not about a place.
/// </summary>
public sealed class CoverageRule
{
    private readonly Dictionary<Guid, SourceRepository> _repositories;
    private readonly HashSet<Guid> _scaleOutWithVault;

    public CoverageRule(IEnumerable<SourceRepository> repositories)
    {
        _repositories = repositories.GroupBy(repository => repository.Uid).ToDictionary(group => group.Key, group => group.First());
        _scaleOutWithVault = _repositories.Values.Where(repository => repository is { IsVault: true, ParentUid: not null }).Select(repository => repository.ParentUid!.Value).ToHashSet();
    }

    /// <summary>Null for a machine that has no backup at all: there is nothing to copy.</summary>
    public Coverage? Of(IReadOnlyCollection<SourceBackup> backups)
    {
        var kept = backups.Where(backup => backup.Role != BackupRole.Other).ToList();
        if (kept.Count == 0)
            return null;
        if (kept.Any(backup => IsVault(backup.RepositoryUid)))
            return Coverage.Vault;
        if (kept.Any(backup => backup.Role == BackupRole.Copy))
            return Coverage.BackupCopy;
        return kept.Any(IsScaleOut) ? Coverage.ScaleOut : Coverage.None;
    }

    private bool IsVault(Guid uid) =>
        _scaleOutWithVault.Contains(uid)
        || (_repositories.GetValueOrDefault(uid) is { } repository && (repository.IsVault || (repository.ParentUid is { } parent && _scaleOutWithVault.Contains(parent))));

    private bool IsScaleOut(SourceBackup backup) =>
        backup.OnScaleOut || (_repositories.GetValueOrDefault(backup.RepositoryUid) is { } repository && (repository.IsScaleOut || repository.ParentUid is not null));
}
