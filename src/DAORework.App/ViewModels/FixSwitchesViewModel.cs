using CommunityToolkit.Mvvm.ComponentModel;
using DAORework.Application.Fixes;
using DAORework.Application.Profiles;
using DAORework.Core.Fixes;

namespace DAORework.App.ViewModels;

/// <summary>
/// The two fix cards' switches, as M4 settled them (ADR-0066 §3): each is on only while its files are as DAORework left
/// them, and says so when Steam's <i>Verify integrity</i> or a game update put the originals back. On Steam's protected
/// copy the 4 GB patch has a lock in place of its switch (ADR-0023), known before anything is pressed.
/// </summary>
public sealed partial class FixSwitchesViewModel : ObservableObject
{
    private const string PutBack = "Steam's Verify integrity or a game update put the original files back, so it's off now. Turn it on again to put it back.";

    private readonly GetProfile _getProfile;
    private readonly ReadSteamProtection _steam;

    public FixSwitchesViewModel(GetProfile getProfile, ReadSteamProtection steam)
    {
        _getProfile = getProfile;
        _steam = steam;
    }

    [ObservableProperty]
    public partial bool LargeAddressAwareOn { get; set; }

    [ObservableProperty]
    public partial bool DxvkOn { get; set; }

    /// <summary>Gets or sets a value indicating whether the game is Steam's protected copy, which the 4 GB patch can't go on.</summary>
    [ObservableProperty]
    public partial bool SteamLocked { get; set; }

    /// <summary>Gets or sets what the 4 GB patch's card says when it was put back outside DAORework, or null.</summary>
    [ObservableProperty]
    public partial string? LargeAddressAwarePutBack { get; set; }

    [ObservableProperty]
    public partial string? DxvkPutBack { get; set; }

    /// <summary>Reads whether the game is Steam's protected copy. A program that can't be read keeps the switch: its plan says why.</summary>
    public async Task LoadAsync(string? profileName, CancellationToken cancellationToken)
    {
        SteamLocked = (await ProfileInstall.ForAsync(_getProfile, profileName, cancellationToken)).TryGetValue(out var install, out _)
            && (await Task.Run(() => _steam.ExecuteAsync(install, cancellationToken), cancellationToken)).TryGetValue(out var locked, out _)
            && locked;
    }

    public void Show(IEnumerable<AppliedFixRow> applied)
    {
        var rows = applied.ToList();
        (LargeAddressAwareOn, LargeAddressAwarePutBack) = StateOf(rows, FixIds.LargeAddressAware);
        (DxvkOn, DxvkPutBack) = StateOf(rows, FixIds.Dxvk);
    }

    private static (bool On, string? PutBack) StateOf(List<AppliedFixRow> rows, string fix) =>
        rows.Find(row => row.Fix == fix) is { } row ? (row.InEffect, row.InEffect ? null : PutBack) : (false, null);
}
