using CommunityToolkit.Mvvm.ComponentModel;

namespace DAORework.App.ViewModels;

/// <content>What <i>Where mods overlap</i> and the cards may claim while the files mods share are still being read (P2.6-61).</content>
public sealed partial class LoadOrderViewModel
{
    /// <summary>Gets whether <see cref="OverlapCount"/> can be believed yet.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SharedCheckNote), nameof(SharedCheckFailed))]
    public partial SharedFilesCheck SharedCheck { get; private set; }

    /// <summary>Gets how many files <i>Where mods overlap</i> counts as shared: those that differ, and those inside archives (P2.6-65).</summary>
    [ObservableProperty]
    public partial int SharedCount { get; private set; }

    /// <summary>Gets a value indicating whether the last check failed, so <i>Where mods overlap</i> shows why.</summary>
    public bool SharedCheckFailed => SharedCheck == SharedFilesCheck.Failed;

    /// <summary>Gets what <i>Where mods overlap</i> says in place of an answer, or null once there is one.</summary>
    public string? SharedCheckNote => SharedCheck switch
    {
        SharedFilesCheck.Checking => "Still checking which files your mods share. This can take a minute.",
        SharedFilesCheck.Failed => "Couldn't check which files your mods share.",
        _ => null,
    };

    /// <summary>Reads the saved order and its conflicts again, dropping any unapplied reordering.</summary>
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        SharedCheck = SharedFilesCheck.Checking;
        await GuardAsync(token => PlanOrderAsync(null, token), cancellationToken);
        if (SharedCheck == SharedFilesCheck.Checking)
        {
            SharedCheck = SharedFilesCheck.Failed;
        }
    }
}
