using CommunityToolkit.Mvvm.ComponentModel;
using DAORework.Application.Mods.Combining;
using DAORework.Application.Profiles;
using DAORework.Core.Mods.Combining;
using DAORework.Core.Mods.Library;

namespace DAORework.App.ViewModels;

/// <summary>
/// What each mod adds to character creation, and what a change gained (P2.10-03, ADR-0050 §4), counted against the
/// game's own copy in the profile's install folder where it can be read. The Library asks for it as it reads its mods;
/// the line under a change's message, <i>Where mods overlap</i> and a preview's options (P2.11-16) use the last count.
/// </summary>
public sealed partial class ChargenMorphAddsViewModel(GetProfile getProfile, CountChargenMorphAdds count, AddedNamesStyleViewModel names) : ObservableObject
{
    private string? _profileName;
    private IReadOnlyList<string>? _lastActive;

    /// <summary>Gets what the last change to the mods that are on gained, such as <i>Character creation has 48 more hairstyles</i>, or null.</summary>
    [ObservableProperty]
    public partial string? LastGain { get; private set; }

    /// <summary>Gets whether the names of what a mod adds show tidied or as written (ADR-0069 §2).</summary>
    public AddedNamesStyleViewModel Names { get; } = names;

    /// <summary>Gets the last count, for the mods the Library last read.</summary>
    public ChargenMorphTally Tally { get; private set; } = ChargenMorphTally.Empty;

    /// <summary>Counts as the Library reads its mods, notes each change to what's on, and says what a combined file adds.</summary>
    public void Attach(LibraryViewModel library, ModActivationViewModel activation, LoadOrderViewModel loadOrder)
    {
        library.CountChargenMorph = CountAsync;
        activation.WillGain = (before, after) => Tally.Gained(before, after)?.WillGain();
        activation.Options.Adds.NamesOf = modId => ChargenMorphNames.Of(Tally.AddsOf(modId)); // The same list as the mod's sheet.
        activation.ActiveModsChanged += (_, _) => NoteActive(activation.ActiveModIds);
        loadOrder.DescribeCombined = modIds => Gained([], modIds);
    }

    public void Load(string? profileName)
    {
        _profileName = profileName;
        Tally = ChargenMorphTally.Empty;
        _lastActive = null; // A profile's first reading of what's on is where it starts, not a gain.
        LastGain = null;
    }

    /// <summary>Notes the mods now on; after the first reading, says what character creation gained since the last.</summary>
    public void NoteActive(IReadOnlyList<string> active)
    {
        ArgumentNullException.ThrowIfNull(active);
        if (_lastActive is not null && _lastActive.Order(StringComparer.Ordinal).SequenceEqual(active.Order(StringComparer.Ordinal)))
        {
            return; // Read again after the change, with nothing new: what it gained still stands.
        }

        LastGain = _lastActive is null ? null : Gained(_lastActive, active);
        _lastActive = active;
    }

    /// <summary>Counts the Library's mods; without an install folder, against what their copies share.</summary>
    public async Task<ChargenMorphTally> CountAsync(IReadOnlyList<LibraryMod> mods, CancellationToken cancellationToken)
    {
        var profileName = _profileName;
        var install = (await ProfileInstall.ForAsync(getProfile, profileName, cancellationToken)).TryGetValue(out var folder, out _) ? folder : null;
        var tally = await Task.Run(() => count.ExecuteAsync(mods, install, cancellationToken), cancellationToken); // Off the window's thread (ADR-0061).
        if (profileName == _profileName)
        {
            Tally = tally; // A count for a profile left meanwhile is dropped.
        }

        return tally;
    }

    /// <summary><i>Character creation has 48 more hairstyles</i>, going from the mods in <paramref name="before"/> to those in <paramref name="after"/>; null when it can't be said in counts.</summary>
    public string? Gained(IEnumerable<string> before, IEnumerable<string> after) => Tally.Gained(before, after)?.Gained();
}
