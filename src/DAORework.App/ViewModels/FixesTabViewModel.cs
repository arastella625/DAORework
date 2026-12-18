namespace DAORework.App.ViewModels;

/// <summary>The Fixes tab (P2.5-06): a card for each fix, with its switch, and turning it on or off through a preview.</summary>
public sealed class FixesTabViewModel
{
    public FixesTabViewModel(FixStatusViewModel status, FixChangeViewModel change, FixSwitchesViewModel switches)
    {
        ArgumentNullException.ThrowIfNull(status);
        ArgumentNullException.ThrowIfNull(change);
        Status = status;
        Change = change;
        Switches = switches;
        change.AfterChangeAsync = status.RefreshAsync;
        status.Applied.CollectionChanged += (_, _) => switches.Show(status.Applied);
    }

    public FixStatusViewModel Status { get; }

    public FixChangeViewModel Change { get; }

    public FixSwitchesViewModel Switches { get; }

    public async Task SelectProfileAsync(string? profileName, CancellationToken cancellationToken = default)
    {
        Change.Load(profileName);
        await Status.LoadAsync(profileName, cancellationToken);
        await Switches.LoadAsync(profileName, cancellationToken);
    }
}
