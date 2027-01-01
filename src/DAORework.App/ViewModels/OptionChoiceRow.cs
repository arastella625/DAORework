using CommunityToolkit.Mvvm.ComponentModel;
using DAORework.Core.Mods.Library;
using DAORework.Core.Mods.Planning;

namespace DAORework.App.ViewModels;

/// <summary>One choice of a mod being turned on, with its options to pick from (ADR-0053 §5).</summary>
public sealed partial class OptionChoiceRow : ObservableObject
{
    private readonly Action _picked;

    internal OptionChoiceRow(PlanChoice choice, string modName, Action picked)
    {
        ModId = choice.ModId;
        Key = choice.Choice.Key;
        Title = string.Equals(modName, choice.Choice.Name, StringComparison.OrdinalIgnoreCase) ? modName : $"{modName}: {choice.Choice.Name}";
        Options = choice.Choice.Options;
        Pick = Options.FirstOrDefault(o => string.Equals(o.Folder, choice.Picked, StringComparison.OrdinalIgnoreCase));
        _picked = picked;
    }

    public string ModId { get; }

    public string Key { get; }

    /// <summary>Gets the mod and the choice, as the author named its folder; just the mod when its folder has the mod's name.</summary>
    public string Title { get; }

    public IReadOnlyList<ModOption> Options { get; }

    /// <summary>Gets or sets the option picked, or null while none is. Picking plans the change again.</summary>
    [ObservableProperty]
    public partial ModOption? Pick { get; set; }

    /// <summary>Says whether this is the same choice, with the same options and the same one picked.</summary>
    internal bool Shows(PlanChoice choice) =>
        ModId == choice.ModId && Key == choice.Choice.Key && Options.SequenceEqual(choice.Choice.Options)
        && string.Equals(Pick?.Folder, choice.Picked, StringComparison.OrdinalIgnoreCase);

    partial void OnPickChanged(ModOption? value)
    {
        if (value is not null)
        {
            _picked?.Invoke();
        }
    }
}
