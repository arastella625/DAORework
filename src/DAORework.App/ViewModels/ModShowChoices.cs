using System.Collections.ObjectModel;

namespace DAORework.App.ViewModels;

/// <summary>What <i>Show</i> on Mods offers (ADR-0066 §3), each with how many mods it would leave.</summary>
public sealed class ModShowChoices
{
    private readonly ModShowChoice[] _all = [.. Enum.GetValues<ModShowFilter>().Select(f => new ModShowChoice(f))];

    /// <summary>Gets the choices there are now: the last two come and go with what they show.</summary>
    public ObservableCollection<ModShowChoice> Listed { get; } = [];

    public ModShowChoice this[ModShowFilter filter] => _all[(int)filter];

    /// <summary>Says how many mods a choice leaves, and whether it is worth listing.</summary>
    public void Count(ModShowFilter filter, int mods, bool isListed = true)
    {
        var choice = this[filter];
        choice.Count(mods);
        if (!isListed)
        {
            Listed.Remove(choice);
        }
        else if (!Listed.Contains(choice))
        {
            Listed.Insert(Listed.Count(c => c.Filter < filter), choice);
        }
    }
}
