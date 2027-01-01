using System.Collections.ObjectModel;
using DAORework.Application.Fixes;
using DAORework.Application.Profiles;
using DAORework.Core.Common;
using DAORework.Core.Fixes;
using DAORework.Core.Mods.Backups;
using DAORework.Core.Mods.Library;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>
/// The fixes DAORework applied to the profile's install folder, whether each is still in effect, and the backups to
/// roll back to, with recovery from a change that did not finish (P2.5-06), as <c>fixes status</c>, <c>fixes
/// rollback</c> and <c>fixes recover</c> do.
/// </summary>
public sealed partial class FixStatusViewModel : RecoverableChangesViewModel
{
    private readonly GetProfile _getProfile;
    private readonly GetFixStatus _status;

    public FixStatusViewModel(GetProfile getProfile, GetFixStatus status, ChangeInProgress change, ILogger<FixStatusViewModel> logger)
        : base(change, logger)
    {
        _getProfile = getProfile;
        _status = status;
    }

    public ObservableCollection<AppliedFixRow> Applied { get; } = [];

    protected override string RollbackConsequence => "the fixes that were on before it are on again.";

    protected override string OthersStay => "Your mods and saves don't change.";

    /// <summary>Gets or sets how a mod that runs inside the game is named: by its Library name, which the Mods tab knows.</summary>
    public Func<string, string> ModName { get; set; } = ModIds.ReadableName;

    protected override Task<Result<string>> FolderAsync(CancellationToken cancellationToken) => ProfileInstall.ForAsync(_getProfile, ProfileName, cancellationToken);

    /// <summary>What <c>fixes status</c> shows. A profile without an install folder has nothing to show, which the first Apply explains.</summary>
    protected override async Task ReadAsync(CancellationToken cancellationToken)
    {
        Applied.Clear();
        Backups.Clear();
        ChangeUnfinished = false;
        if (!(await FolderAsync(cancellationToken)).TryGetValue(out var install, out _))
        {
            return;
        }

        if (!(await Task.Run(() => _status.ExecuteAsync(install, cancellationToken), cancellationToken)).TryGetValue(out var status, out var error))
        {
            ReportError(error);
            return;
        }

        Applied.Clear(); // Another read may have filled it meanwhile.
        foreach (var fix in status.Applied)
        {
            Applied.Add(AppliedFixRow.From(fix));
        }

        ChangeUnfinished = status.ChangeUnfinished;

        // What is on now includes mods that run inside the game, which share this record (ADR-0033 §4).
        ShowBackups(status.Backups, status.Record?.ActiveModIds ?? [.. status.Applied.Select(f => f.LibraryId)], status.Record, DeploymentChangeText.Fixes, FixName, "no fixes");
    }

    /// <summary>
    /// A fix is recorded by its library id, fixes/&lt;entry&gt;, whose entry starts with the fix's id: it reads as the fix's
    /// name ("4 GB patch", "DXVK"), and an entry of a fix DAORework does not know as the entry. A mod that runs inside the
    /// game, which shares this record (ADR-0033 §4), reads as the Mods tab names it.
    /// </summary>
    private string FixName(string libraryId)
    {
        if (!FixIds.IsFixEntry(libraryId))
        {
            return ModName(libraryId);
        }

        return FixIds.KnownFixOf(libraryId) is { } fix
            ? FixIds.DisplayName(fix)
            : libraryId[(libraryId.LastIndexOf('/') + 1)..];
    }
}
