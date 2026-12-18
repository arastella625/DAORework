using System.Collections.ObjectModel;
using DAORework.Core.Mods.Planning;

namespace DAORework.App.ViewModels;

/// <summary>
/// The choices of the mods a <i>Turn on</i> preview turns on (ADR-0053 §5): one row each, with its options. Every pick
/// plans the change again, so the preview always shows what <i>Apply</i> would do, and <i>Apply</i> waits for them all.
/// </summary>
public sealed class OptionPicks
{
    public ObservableCollection<OptionChoiceRow> Choices { get; } = [];

    /// <summary>Gets what each of those mods adds to character creation, by name (P2.11-16).</summary>
    public OptionModAdds Adds { get; } = new();

    /// <summary>Gets the picks made so far.</summary>
    public IReadOnlyList<ModPick> Picks => [.. Choices.Where(c => c.Pick is not null).Select(c => new ModPick(c.ModId, c.Key, c.Pick!.Folder))];

    /// <param name="choices">The plan's choices.</param>
    /// <param name="nameOf">How a mod is named.</param>
    /// <param name="picked">What runs when a pick changes: planning the change again with <see cref="Picks"/>.</param>
    public void Show(IReadOnlyList<PlanChoice> choices, Func<string, string> nameOf, Action picked)
    {
        ArgumentNullException.ThrowIfNull(choices);
        ArgumentNullException.ThrowIfNull(nameOf);
        if (Choices.Count == choices.Count && Choices.Zip(choices).All(pair => pair.First.Shows(pair.Second)))
        {
            return; // Planned again after a pick: the same rows keep the player's place, as Keep one of each does.
        }

        Choices.Clear();
        Adds.Show(choices, nameOf);
        foreach (var choice in choices)
        {
            Choices.Add(new OptionChoiceRow(choice, nameOf(choice.ModId), picked));
        }
    }

    public void Clear()
    {
        Choices.Clear();
        Adds.Clear();
    }
}
