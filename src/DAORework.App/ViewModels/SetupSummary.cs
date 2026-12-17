using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DAORework.App.ViewModels;

/// <summary>
/// The tiles at the top of Mods (ADR-0066 §3): each kind of mod and where mods overlap, with what is on and whether it is
/// ready. Worked out from the Mods tab's own lists as they change, so it reads nothing itself.
/// </summary>
public sealed partial class SetupSummary : ObservableObject
{
    private readonly ModsTabViewModel _mods;

    public SetupSummary(ModsTabViewModel mods)
    {
        ArgumentNullException.ThrowIfNull(mods);
        _mods = mods;
        mods.Filter.Updated += (_, _) => Update(); // It watches both lists, and each mod's marks.
        mods.LoadOrder.PropertyChanged += OnLoadOrderChanged;
        Update();
    }

    public ObservableCollection<SetupPart> Parts { get; } = [];

    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Body { get; set; } = string.Empty;

    /// <summary>Gets a value indicating whether any mod is on, so a problem could come from one.</summary>
    [ObservableProperty]
    public partial bool HasModsOn { get; private set; }

    /// <summary>Gets or sets a value indicating whether the last check found the game reading another documents folder (ADR-0046), so the mods here don't reach it.</summary>
    [ObservableProperty]
    public partial bool GameReadsElsewhere { get; set; }

    partial void OnGameReadsElsewhereChanged(bool value) => Update();

    private void OnLoadOrderChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(LoadOrderViewModel.CombinedCount) or nameof(LoadOrderViewModel.OverlapCount) or nameof(LoadOrderViewModel.SharedCount) or nameof(LoadOrderViewModel.SharedCheck))
        {
            Update();
        }
    }

    private void Update()
    {
        var library = _mods.Library.Mods;
        var found = _mods.Filter.Unlisted;
        HasModsOn = library.Any(m => m.IsActive);
        var check = HasModsOn ? _mods.LoadOrder.SharedCheck : SharedFilesCheck.Done; // With nothing on, nothing can be shared.
        SetupPart[] parts =
        [
            OfKind("Add-ins", ModKindFilter.AddIns, found.Count(m => m.IsAddIn)),
            OverrideMods(OfKind("Override mods", ModKindFilter.OverrideMods, found.Count(m => !m.IsAddIn)), check),
            OfKind("Runs in the game", ModKindFilter.RunsInGame, 0),
            CombinedFiles(check),
        ];
        for (var i = 0; i < parts.Length; i++)
        {
            if (i == Parts.Count)
            {
                Parts.Add(parts[i]);
            }
            else if (Parts[i] != parts[i])
            {
                Parts[i] = parts[i]; // Only a tile that says something new is made again, so the one just pressed keeps the keyboard.
            }
        }

        Say(parts.All(p => p.IsReady), found.Count > 0, library.Count == 0 && found.Count == 0, check);
    }

    private SetupPart OfKind(string title, ModKindFilter kind, int found)
    {
        var on = _mods.Library.Mods.Where(m => m.Tile == kind && m.IsActive).ToList();
        var looks = on.Any(m => m.NeedsALook);
        return new(title, Count(on.Count, found), looks ? "Needs a look" : "Ready", !looks, HomeTarget.ModsLibrary, kind);
    }

    // Override mods are ready only once the files they share are known, and none is left to settle.
    private SetupPart OverrideMods(SetupPart mods, SharedFilesCheck check) => (Unknown(check), _mods.LoadOrder.OverlapCount) switch
    {
        ({ } unknown, _) => mods with { Status = unknown, IsReady = false, IsChecking = check == SharedFilesCheck.Checking },
        (_, > 0 and var overlaps) => mods with { Status = Counted.Of(overlaps, "overlap"), IsReady = false, Target = HomeTarget.ModsArrange },
        _ => mods,
    };

    private SetupPart CombinedFiles(SharedFilesCheck check) => new(
        "Where mods overlap",
        check == SharedFilesCheck.Done ? CombinedCount(_mods.LoadOrder.CombinedCount, _mods.LoadOrder.SharedCount) : "Not known yet",
        Unknown(check) ?? "Ready",
        check == SharedFilesCheck.Done,
        HomeTarget.ModsCombined,
        ModKindFilter.CombinedFiles,
        check == SharedFilesCheck.Checking);

    private void Say(bool ready, bool unmanaged, bool noMods, SharedFilesCheck check)
    {
        var checking = check == SharedFilesCheck.Checking && !unmanaged;
        var elsewhere = GameReadsElsewhere && !noMods;
        Title = noMods ? "No mods yet" : checking ? "Checking your mods" : ready && !unmanaged && !elsewhere ? "Everything is in place" : "Almost there";
        Body = (noMods, ready, unmanaged) switch
        {
            (true, _, _) => "Your mods will show here once you've added some.",
            _ when elsewhere => "Your mods are in a documents folder the game doesn't read. Worth a look says which.",
            (_, _, true) => "Some mods in your game aren't looked after by DAORework yet.",
            (_, true, _) => "Your add-ins and override mods are all set.",
            _ when checking => "Seeing which files your mods share. This can take a minute.",
            _ when check == SharedFilesCheck.Failed => "DAORework couldn't check which files your mods share. Where mods overlap says why.",
            _ => "Some mods change the same file. Arrange them to choose which one wins.",
        };
    }

    /// <summary>What a card says in place of <i>Ready</i> until the shared files are known.</summary>
    private static string? Unknown(SharedFilesCheck check) => check switch
    {
        SharedFilesCheck.Checking => "Checking",
        SharedFilesCheck.Failed => "Couldn't check",
        _ => null,
    };

    /// <summary>The card lists files mods share as well as merged ones, so "None" is only true of neither.</summary>
    private static string CombinedCount(int combined, int shared) => (combined, shared) switch
    {
        (0, 0) => "None",
        (0, _) => $"{shared} shared",
        (_, 0) => $"{combined} combined",
        _ => $"{combined} combined · {shared} shared",
    };

    private static string Count(int on, int found) =>
        found == 0 ? $"{on} on" : $"{on} on · {found} found in your game";
}
