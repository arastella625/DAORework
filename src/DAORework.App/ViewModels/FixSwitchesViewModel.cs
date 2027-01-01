using CommunityToolkit.Mvvm.ComponentModel;
using DAORework.Application.Fixes;
using DAORework.Application.Profiles;
using DAORework.Core.Fixes;

namespace DAORework.App.ViewModels;

/// <summary>
/// The two fix cards' switches, as M4 settled them (ADR-0066 §3): each is on only while its files are as DAORework left
/// them, and says so when they no longer are, with no more about why than the files show. On Steam's protected
/// copy the 4 GB patch has a lock in place of its switch (ADR-0023), known before anything is pressed, unless DAORework
/// patched it before that rule, when its switch stays to take the patch off. A flag on a program DAORework didn't patch, or
/// that took the place of the one it did, is said, not offered.
/// Until both the record and the program are read, neither is said to be on or off.
/// </summary>
public sealed partial class FixSwitchesViewModel : ObservableObject
{
    private const string LaaGone = "The game's program isn't the one DAORework patched any more, so the patch is off now. A game update or Steam's Verify integrity can do that. Turn it on again to put it back.";
    private const string DxvkGone = "DXVK's file isn't in your game folder any more, so it's off now. Set it up again to put it back.";
    private const string DxvkReplaced = "Something other than DAORework put another file in DXVK's place, so DAORework leaves it as it is. To set DXVK up again, first move d3d9.dll out of bin_ship in your game folder.";

    private readonly GetProfile _getProfile;
    private readonly ReadGameProgramState _read;
    private bool _laaGone; // DAORework patched the program, and it isn't that one now.
    private string? _profile; // The one picked, so a late read of the one left is dropped.
    private int _asked; // One more for each read asked for, so an older one that ends later is dropped.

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
    [NotifyPropertyChangedFor(nameof(ShowsSwitch), nameof(SetElsewhere), nameof(LargeAddressAwarePutBack))]
    public partial bool FlagSet { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsSetUp))]
    public partial string? DxvkPutBack { get; set; }

    /// <summary>Gets or sets what the fixes DAORework doesn't know, such as one a newer version applied, say on the page, or null.</summary>
    [ObservableProperty]
    public partial string? Others { get; set; }

    public bool ShowsLock => SteamLocked && !LargeAddressAwareOn;

    /// <summary>Gets a value indicating whether the flag is set, but not by DAORework: there's nothing for it to turn on or off.</summary>
    public bool SetElsewhere => !SteamLocked && FlagSet && !LargeAddressAwareOn;

    public bool ShowsSwitch => IsKnown && !ShowsLock && !SetElsewhere;

    /// <summary>Gets a value indicating whether DXVK can be set up: never over another tool's file, which DAORework would refuse.</summary>
    public bool ShowsSetUp => IsKnown && !DxvkOn && !DxvkIsAnothers;

    /// <summary>Gets a value indicating whether another tool's file is in DXVK's place.</summary>
    public bool DxvkIsAnothers => DxvkPutBack == DxvkReplaced;

    /// <summary>Gets why the 4 GB patch is off, when DAORework had put it on. On Steam's copy, that's as it should be.</summary>
    public string? LargeAddressAwarePutBack => _laaGone && !SteamLocked && !FlagSet ? LaaGone : null;

    /// <summary>Starts over for another profile, whose game folder is read only after its mods.</summary>
    public void Forget(string? profileName)
    {
        _asked++;
        _profile = profileName;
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
        if (profileName != _profile)
        {
            return;
        }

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
        var laa = rows.Find(row => row.Fix == FixIds.LargeAddressAware);
        LargeAddressAwareOn = laa is { InEffect: true };
        _laaGone = laa is { InEffect: false };
        OnPropertyChanged(nameof(LargeAddressAwarePutBack));
        var dxvk = rows.Find(row => row.Fix == FixIds.Dxvk);
        DxvkOn = dxvk is { InEffect: true };
        DxvkPutBack = dxvk is not { InEffect: false } ? null : dxvk.Replaced ? DxvkReplaced : DxvkGone;
        var others = rows.Where(row => row.Fix is null).Select(row => row.Title).ToList();
        Others = others.Count == 0 ? null : $"Also on through DAORework: {string.Join(", ", others)}.";
    }
}
