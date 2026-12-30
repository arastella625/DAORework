using CommunityToolkit.Mvvm.ComponentModel;
using DAORework.Core.Mods;

namespace DAORework.App.ViewModels;

/// <summary>
/// One of the guide's four lanterns along its foot (MOCK-PASSES M8): dark until its step is done, then lit, and it
/// burns where it was lit this time. Pressing it goes to its step.
/// </summary>
public sealed partial class GuideLantern(int index, string title) : ObservableObject
{
    /// <summary>Gets which step it stands for, counted from 0.</summary>
    public int Index { get; } = index;

    public string Title { get; } = title;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Said), nameof(Tint))]
    public partial bool IsDone { get; private set; }

    /// <summary>Gets a value indicating whether its step is the one shown.</summary>
    [ObservableProperty]
    public partial bool IsCurrent { get; private set; }

    /// <summary>Gets a value indicating whether it was lit while the guide showed: that one plays its flame (ADR-0057 §1).</summary>
    [ObservableProperty]
    public partial bool JustLit { get; private set; }

    /// <summary>Gets what a screen reader says.</summary>
    public string Said => IsDone ? $"{Title}, done" : Title;

    /// <summary>Gets the theme token it's drawn in: the success colour once lit.</summary>
    public string Tint => IsDone ? "Success" : "TextSecondary";

    /// <summary>Follows its step. <paramref name="watched"/> says the guide showed before, so a step done now lights here.</summary>
    public void Show(GuideStep step, bool isCurrent, bool watched)
    {
        ArgumentNullException.ThrowIfNull(step);
        JustLit = step.IsDone && (JustLit || (watched && !IsDone));
        IsDone = step.IsDone;
        IsCurrent = isCurrent;
    }

    /// <summary>Another lantern was lit, so this one rests: one flame at a time (ADR-0057 §2).</summary>
    public void Rest() => JustLit = false;
}
