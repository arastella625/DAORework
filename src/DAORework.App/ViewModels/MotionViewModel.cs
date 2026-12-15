using CommunityToolkit.Mvvm.ComponentModel;
using DAORework.Application.Abstractions;
using DAORework.Application.Preferences;
using DAORework.Core.Preferences;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>
/// <i>Motion</i> in Settings (ADR-0057 §4): whether the window's pictures move, for the whole app. <i>Follow Windows</i>
/// is the default. A pick shows at once and is remembered.
/// </summary>
public sealed partial class MotionViewModel(GetPreferences getPreferences, SetMotion setMotion, ISystemAnimations system, ILogger<MotionViewModel> logger)
    : PageViewModel(logger)
{
    private bool _loaded;
    private bool _picked;

    /// <summary>Gets the choices, in <see cref="MotionChoice"/>'s order, as Settings names them.</summary>
    public static IReadOnlyList<string> Choices { get; } = ["Follow Windows", "On", "Off"];

    /// <summary>Gets or sets which of <see cref="Choices"/> is picked.</summary>
    public int Picked
    {
        get
        {
            return (int)Choice;
        }

        set
        {
            if (Enum.IsDefined((MotionChoice)value) && value != Picked)
            {
                (Choice, _picked) = ((MotionChoice)value, true);
                Refresh();
                Saving = SaveAsync(Saving);
            }
        }
    }

    /// <summary>Gets a value indicating whether pictures move while the window is active. Off until the choice has been read.</summary>
    [ObservableProperty]
    public partial bool IsWanted { get; private set; }

    /// <summary>Gets the last pick's save.</summary>
    public Task Saving { get; private set; } = Task.CompletedTask;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Picked))]
    private partial MotionChoice Choice { get; set; }

    /// <summary>Reads the choice, once at the start. A preferences file that can't be read follows Windows.</summary>
    public Task LoadAsync(CancellationToken cancellationToken = default) =>
        GuardAsync(
            async token =>
            {
                var read = await Task.Run(() => getPreferences.ExecuteAsync(new GetPreferencesRequest(), token), token);
                if (!_picked && read.TryGetValue(out var preferences, out _))
                {
                    Choice = preferences.Motion; // A pick made meanwhile stands.
                }

                _loaded = true;
                Refresh();
            },
            cancellationToken);

    /// <summary>Works it out again. The window asks as it becomes active, as Windows' setting may have changed meanwhile.</summary>
    public void Refresh() =>
        IsWanted = (_loaded || _picked) && Choice switch
        {
            MotionChoice.On => true,
            MotionChoice.Off => false,
            _ => system.AreOn,
        };

    // Each save waits for the one before and saves the latest pick, so quick picks keep the last one.
    private Task SaveAsync(Task before) =>
        GuardAsync(
            async token =>
            {
                await before;
                var saved = await Task.Run(() => setMotion.ExecuteAsync(Choice, token), token); // Off the window's thread (ADR-0061).
                if (saved.Error is { } error)
                {
                    ReportError(error);
                    return;
                }

                ReportStatus(string.Empty); // An earlier pick's error is over.
            },
            CancellationToken.None);
}
