using System.Collections.ObjectModel;
using DAORework.Core.Mods.Combining;
using DAORework.Core.Mods.Planning;

namespace DAORework.App.ViewModels;

/// <summary>
/// The same list as <i>About this mod</i>, wherever a mod's options are chosen (P2.11-16, ADR-0069 §5): what each mod
/// in a preview's choices adds to character creation, by name. <c>chargenmorphcfg.xml</c> is never part of an option,
/// so the list doesn't change with the pick.
/// </summary>
public sealed class OptionModAdds
{
    public ObservableCollection<OptionModAdded> Mods { get; } = [];

    /// <summary>Gets or sets how a mod's additions are named, from the last count; nothing is listed until it is set.</summary>
    public Func<string, IReadOnlyList<ChargenMorphKindNames>>? NamesOf { get; set; }

    /// <param name="choices">The plan's choices.</param>
    /// <param name="nameOf">How a mod is named.</param>
    public void Show(IReadOnlyList<PlanChoice> choices, Func<string, string> nameOf)
    {
        ArgumentNullException.ThrowIfNull(choices);
        ArgumentNullException.ThrowIfNull(nameOf);
        Mods.Clear();
        foreach (var modId in choices.Select(c => c.ModId).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (NamesOf?.Invoke(modId) is { Count: > 0 } kinds)
            {
                Mods.Add(new OptionModAdded(modId, $"What {nameOf(modId)} adds", kinds));
            }
        }
    }

    public void Clear() => Mods.Clear();
}
