using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DAORework.Core.Mods;

namespace DAORework.App.ViewModels;

/// <summary>
/// What Home says for a moment, in place of its headline (ADR-0066 §2): while a change is made, once it's in, and as the
/// game starts. <i>Play</i>'s moment fills the window first, where pictures may move, until it's over or skipped.
/// </summary>
public sealed partial class HomeMomentViewModel : ObservableObject
{
    private int _shown;

    /// <summary>Gets or sets how long the card says that a change is in, or that the game is starting.</summary>
    public TimeSpan CardStays { get; set; } = TimeSpan.FromSeconds(4);

    /// <summary>Gets or sets how long <i>Play</i>'s moment fills the window.</summary>
    public TimeSpan WindowStays { get; set; } = TimeSpan.FromSeconds(2.6);

    /// <summary>Gets or sets whether <i>Play</i>'s moment may fill the window, which the window knows: not with motion off, nor in a plain look.</summary>
    public Func<bool>? MayFillTheWindow { get; set; }

    /// <summary>Gets what the card says for now, or null for its own headline.</summary>
    [ObservableProperty]
    public partial HomeHeadline? Card { get; private set; }

    /// <summary>Gets what fills the window for now, or null.</summary>
    [ObservableProperty]
    public partial HomeHeadline? Filling { get; private set; }

    /// <summary>Follows the changes made to mods, and those undone.</summary>
    public void Watch(ChangeInProgress change)
    {
        ArgumentNullException.ThrowIfNull(change);
        change.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(ChangeInProgress.IsRunning))
            {
                return;
            }

            if (change.IsRunning)
            {
                Show(HomeMoments.MakingChanges);
            }
            else if (change.WentIn)
            {
                _ = ShowForAWhileAsync(HomeMoments.Done);
            }
            else
            {
                Show(null);
            }
        };
    }

    /// <summary>The game has started: the doors swing open over the whole window, or the card says so at once.</summary>
    public async Task StartAsync()
    {
        Show(HomeMoments.Starting);
        if (MayFillTheWindow?.Invoke() == true)
        {
            var shown = _shown;
            Filling = HomeMoments.Starting;
            await Task.Delay(WindowStays);
            if (shown != _shown)
            {
                return; // Skipped, or the game was started again.
            }
        }

        await EndFillingAsync();
    }

    /// <summary>A click or any key: on to the card.</summary>
    [RelayCommand]
    private Task SkipAsync() => Filling is null ? Task.CompletedTask : EndFillingAsync();

    private Task EndFillingAsync()
    {
        Filling = null;
        return ShowForAWhileAsync(HomeMoments.Starting);
    }

    private async Task ShowForAWhileAsync(HomeHeadline card)
    {
        var shown = Show(card);
        await Task.Delay(CardStays);
        if (shown == _shown)
        {
            Card = null;
        }
    }

    private int Show(HomeHeadline? card)
    {
        Card = card;
        return ++_shown;
    }
}
