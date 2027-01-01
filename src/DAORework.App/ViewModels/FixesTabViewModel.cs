using System.ComponentModel;

namespace DAORework.App.ViewModels;

/// <summary>
/// The Fixes tab (P2.5-06): a card for each fix, with its switch, and turning it on or off through a preview; then
/// <i>When something goes wrong</i>.
/// </summary>
public sealed class FixesTabViewModel
{
    private readonly ChangeInProgress _running;
    private GameProgramChangeViewModel? _programs;
    private bool _owed; // A look put off until the change that is running ends.

    public FixesTabViewModel(FixStatusViewModel status, FixChangeViewModel change, FixSwitchesViewModel switches, ChangeInProgress running)
    {
        ArgumentNullException.ThrowIfNull(status);
        ArgumentNullException.ThrowIfNull(change);
        Status = status;
        Change = change;
        Switches = switches;
        _running = running;
        running.PropertyChanged += LookOnceItEnds;
        change.AfterChangeAsync = async token =>
        {
            await status.RefreshAsync(token);
            await Reading; // So the switch has moved once the change is said to be done.
        };
        status.PropertyChanged += ReadAgain;
    }

    public FixStatusViewModel Status { get; }

    public FixChangeViewModel Change { get; }

    public FixSwitchesViewModel Switches { get; }

    /// <summary>Gets or sets <i>When something goes wrong</i>, whose parts are the Mods page's, set as the window is made.</summary>
    public TroubleViewModel? Trouble { get; set; }

    /// <summary>Gets the program's last read, after the record's, which is waited for as <c>CheckingGame</c> is.</summary>
    public Task Reading { get; private set; } = Task.CompletedTask;

    /// <summary>Waits for the mods that run inside the game too, which change the same folder without <see cref="ChangeInProgress"/>.</summary>
    public void Watch(GameProgramChangeViewModel programs)
    {
        ArgumentNullException.ThrowIfNull(programs);
        _programs = programs;
        programs.PropertyChanged += LookOnceItEnds;
    }

    /// <summary>As the player comes back: they may have moved away the file in DXVK's place, as its card asks. Not
    /// while a change runs, which would read as one that stopped: a fix's own reads the status as it ends, and any other
    /// is followed by the look put off.</summary>
    public void LookAgain()
    {
        _owed = false;
        if (!Switches.DxvkIsAnothers || Status.IsBusy || Change.IsBusy)
        {
            return;
        }

        if (_running.IsRunning || _programs is { IsBusy: true })
        {
            _owed = true;
            return;
        }

        _ = Status.RefreshAsync(); // The program is read again once it ends.
    }

    public async Task SelectProfileAsync(string? profileName, CancellationToken cancellationToken = default)
    {
        Change.Load(profileName);
        await Status.LoadAsync(profileName, cancellationToken);
        await Reading; // Started as the record's read ended.
    }

    private void LookOnceItEnds(object? sender, PropertyChangedEventArgs e)
    {
        if (_owed && e.PropertyName is (nameof(ChangeInProgress.IsRunning) or nameof(PageViewModel.IsBusy)))
        {
            LookAgain();
        }
    }

    // Whatever changed the record (a fix turned on or off, undone in History, or a new game folder) may have changed the
    // program too, so it's read again once the record has been.
    private void ReadAgain(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Status.IsBusy) && !Status.IsBusy)
        {
            Reading = Switches.LoadAsync(Status.ProfileName, [.. Status.Applied], CancellationToken.None);
        }
    }
}
