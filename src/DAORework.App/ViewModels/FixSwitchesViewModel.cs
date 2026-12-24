using CommunityToolkit.Mvvm.ComponentModel;
using DAORework.Application.Fixes;
using DAORework.Application.Profiles;
using DAORework.Core.Fixes;

namespace DAORework.App.ViewModels;

/// <summary>
/// The two fix cards' switches, as M4 settled them (ADR-0066 §3): each is on only while its files are as DAORework left
/// them, and says so when Steam's <i>Verify integrity</i> or a game update put the originals back. On Steam's protected
/// copy the 4 GB patch has a lock in place of its switch (ADR-0023), known before anything is pressed, unless DAORework
/// patched it before that rule, when its switch stays to take the patch off. A flag another tool set is said, not offered.
/// Until both the record and the program are read, neither is said to be on or off.
/// </summary>
public sealed partial class FixSwitchesViewModel : ObservableObject
{
    private const string PutBack = "Steam's Verify integrity or a game update put the original files back, so it's off now.";

    private readonly GetProfile _getProfile;
    private readonly ReadGameProgramState _read;
    private string? _laaPutBack;
    private int _asked; // One more for each read asked for, so an older one that ends later is dropped.
    private bool _laaRecorded; // DAORework's, in effect or not: the flag isn't another tool's then.

    public FixSwitchesViewModel(GetProfile getProfile, ReadGameProgramState read)
    {
        _getProfile = getProfile;
        _read = read;
    }

    /// <summary>Gets a value indicating whether the cards are of the profile chosen: false from its choice until its game folder is read.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsSwitch), nameof(ShowsSetUp))]
    public partial bool IsKnown { get; private set; } = true;

    /// <summary>Gets or sets a value indicating whether the 4 GB patch DAORework applied is in effect.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsLock), nameof(ShowsSwitch), nameof(SetElsewhere))]
    public partial bool LargeAddressAwareOn { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsSetUp))]
    public partial bool DxvkOn { get; set; }

    /// <summary>Gets or sets a value indicating whether the game is Steam's protected copy, which the 4 GB patch can't go on.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsLock), nameof(ShowsSwitch), nameof(SetElsewhere), nameof(LargeAddressAwarePutBack))]
    public partial bool SteamLocked { get; set; }

    /// <summary>Gets or sets a value indicating whether the game's program has the 4 GB flag, whoever set it.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsSwitch), nameof(SetElsewhere))]
    public partial bool FlagSet { get; set; }

    [ObservableProperty]
    public partial string? DxvkPutBack { get; set; }

    /// <summary>Gets or sets what the fixes DAORework doesn't know, such as one a newer version applied, say on the page, or null.</summary>
    [ObservableProperty]
    public partial string? Others { get; set; }

    public bool ShowsLock => SteamLocked && !LargeAddressAwareOn;

    /// <summary>Gets a value indicating whether another tool set the flag: there's nothing for DAORework to turn on or off.</summary>
    public bool SetElsewhere => !SteamLocked && FlagSet && !_laaRecorded;

    public bool ShowsSwitch => IsKnown && !ShowsLock && !SetElsewhere;

    public bool ShowsSetUp => IsKnown && !DxvkOn;

    /// <summary>Gets why the 4 GB patch is off, when Steam or an update put the original back. On Steam's copy, that's as it should be.</summary>
    public string? LargeAddressAwarePutBack => SteamLocked ? null : _laaPutBack;

    /// <summary>Starts over for another profile, whose game folder is read only after its mods.</summary>
    public void Forget(string? profileName)
    {
        _asked++;
        (SteamLocked, FlagSet) = (false, false);
        Show([]);
        IsKnown = profileName is null; // Without one there's nothing to read.
    }

    /// <summary>
    /// Reads the game's program, then shows it with what the record says is <paramref name="applied"/>, so the two never
    /// disagree on the card. A program that can't be read keeps the switch, and its plan says why.
    /// </summary>
    public async Task LoadAsync(string? profileName, IReadOnlyList<AppliedFixRow> applied, CancellationToken cancellationToken)
    {
        var asked = ++_asked;
        var state = new GameProgramState(false, false);
        if ((await ProfileInstall.ForAsync(_getProfile, profileName, cancellationToken)).TryGetValue(out var install, out _)
            && (await Task.Run(() => _read.ExecuteAsync(install, cancellationToken), cancellationToken)).TryGetValue(out var read, out _))
        {
            state = read;
        }

        if (asked != _asked)
        {
            return;
        }

        (SteamLocked, FlagSet) = (state.SteamProtected, state.LargeAddressAware);
        Show(applied);
        IsKnown = true;
    }

    public void Show(IEnumerable<AppliedFixRow> applied)
    {
        var rows = applied.ToList();
        _laaRecorded = rows.Exists(row => row.Fix == FixIds.LargeAddressAware);
        (LargeAddressAwareOn, _laaPutBack) = StateOf(rows, FixIds.LargeAddressAware, "Turn it on again to put it back.");
        OnPropertyChanged(nameof(LargeAddressAwarePutBack));
        OnPropertyChanged(nameof(SetElsewhere));
        OnPropertyChanged(nameof(ShowsSwitch));
        (DxvkOn, DxvkPutBack) = StateOf(rows, FixIds.Dxvk, "Set it up again to put it back.");
        var others = rows.Where(row => row.Fix is null).Select(row => row.Title).ToList();
        Others = others.Count == 0 ? null : $"Also on through DAORework: {string.Join(", ", others)}.";
    }

    private static (bool On, string? PutBack) StateOf(List<AppliedFixRow> rows, string fix, string again) =>
        rows.Find(row => row.Fix == fix) is { } row ? (row.InEffect, row.InEffect ? null : $"{PutBack} {again}") : (false, null);
}
