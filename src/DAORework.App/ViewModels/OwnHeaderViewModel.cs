using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DAORework.App.Services;
using DAORework.Application.Headers;
using DAORework.Application.Preferences;
using DAORework.Core.Common;
using DAORework.Core.Headers;
using DAORework.Core.Preferences;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>
/// <i>Header</i> in Settings (ADR-0065): what is behind the header, for the whole app, and the player's own picture. A
/// pick shows at once and is remembered. One that can't be read changes nothing.
/// </summary>
public sealed partial class OwnHeaderViewModel(GetPreferences getPreferences, SetHeader setHeader, HeaderFiles files, IPathPicker picker, ILogger<OwnHeaderViewModel> logger)
    : PageViewModel(logger)
{
    private static readonly string[] _patterns = ["*.aseprite", "*.ase", "*.gif", "*.png"];

    private bool _picked;
    private bool _pickedColours;

    /// <summary>Gets the choices, in <see cref="HeaderChoice"/>'s order, as Settings names them.</summary>
    public static IReadOnlyList<string> Choices { get; } = ["The look's own", "Your own", "Nothing"];

    /// <summary>Gets whose colours it can be in, in <see cref="HeaderColours"/>' order.</summary>
    public static IReadOnlyList<string> ColourChoices { get; } = ["The picture's own", "The look's"];

    /// <summary>Gets or sets which of <see cref="Choices"/> is picked.</summary>
    public int Picked
    {
        get
        {
            return (int)Choice;
        }

        set
        {
            if (Enum.IsDefined((HeaderChoice)value) && value != Picked)
            {
                (Choice, _picked) = ((HeaderChoice)value, true);
                Keep();
            }
        }
    }

    /// <summary>Gets or sets which of <see cref="ColourChoices"/> is picked.</summary>
    public int PickedColours
    {
        get
        {
            return (int)Colours;
        }

        set
        {
            if (Enum.IsDefined((HeaderColours)value) && value != PickedColours)
            {
                (Colours, _pickedColours) = ((HeaderColours)value, true);
                Keep();
            }
        }
    }

    /// <summary>Gets the player's own header, or null until there is one.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Drawn), nameof(IsTheLooks), nameof(Name), nameof(About), nameof(ChooseWords))]
    public partial OwnHeader? Own { get; private set; }

    /// <summary>Gets the picture the header draws, or null when it isn't the player's own.</summary>
    public HeaderPicture? Drawn => IsOwn ? Own?.Picture : null;

    /// <summary>Gets a value indicating whether the look's backdrop shows, as it does until the player has a picture.</summary>
    public bool IsTheLooks => Choice == HeaderChoice.Look || (IsOwn && Own is null);

    public bool IsOwn => Choice == HeaderChoice.Own;

    public bool InLookColours => Colours == HeaderColours.Look;

    public string Name => Own?.Name ?? "Drop your picture here";

    public string About => Own is not { Picture: var picture }
        ? "An Aseprite file, a GIF or a PNG, up to 64 pixels tall."
        : $"{picture.Width} by {picture.Height}, {Count(picture.FrameTimes.Count, "frame")}, {Count(picture.Layers.Count, "layer")}. It's fainter behind the words where they'd be hard to read.";

    public string ChooseWords => Own is null ? "Choose a file" : "Change it";

    /// <summary>Gets the last change's save.</summary>
    public Task Saving { get; private set; } = Task.CompletedTask;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Picked), nameof(IsOwn), nameof(IsTheLooks), nameof(Drawn))]
    private partial HeaderChoice Choice { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PickedColours), nameof(InLookColours))]
    private partial HeaderColours Colours { get; set; }

    /// <summary>Reads the choice and the picture, once at the start. Without them the header is the look's own.</summary>
    public Task LoadAsync(CancellationToken cancellationToken = default) =>
        Saving = GuardAsync( // A pick made meanwhile is saved after it, with what it read of the other.
            async token =>
            {
                var read = await Task.Run(() => getPreferences.ExecuteAsync(new GetPreferencesRequest(), token), token);
                if (!read.TryGetValue(out var preferences, out _))
                {
                    return; // The header stays the look's own.
                }

                if (!(await files.LoadAsync(token)).TryGetValue(out var own, out var error))
                {
                    ReportError(error);
                }

                Own = own;

                // A pick made meanwhile stands.
                Colours = _pickedColours ? Colours : preferences.HeaderColours;
                Choice = _picked ? Choice : preferences.Header;
            },
            cancellationToken);

    /// <summary>Puts the file at <paramref name="path"/> behind the header, as when it's dropped on the card.</summary>
    public Task UseAsync(string path, CancellationToken cancellationToken = default) => ShowAsync(token => files.ChooseAsync(path, token), cancellationToken);

    [RelayCommand]
    private async Task ChooseAsync(CancellationToken cancellationToken)
    {
        string? path = null;
        await GuardAsync(
            async token => path = await picker.PickFileAsync("Choose a picture for the header", "Aseprite, GIF and PNG", _patterns, token), cancellationToken);
        if (path is not null)
        {
            await UseAsync(path, cancellationToken);
        }
    }

    [RelayCommand]
    private Task TryOursAsync(CancellationToken cancellationToken) => ShowAsync(files.TryOursAsync, cancellationToken);

    [RelayCommand]
    private Task SaveOursAsync(CancellationToken cancellationToken) =>
        GuardAsync(
            async token =>
            {
                if (await picker.PickSaveFileAsync("Save our header to paint over", HeaderFiles.StarterName, "Aseprite", ["*.aseprite"], token) is not { } path)
                {
                    return;
                }

                if ((await files.SaveOursAsync(path, token)).Error is { } error)
                {
                    ReportError(error);
                    return;
                }

                ReportSuccess("Saved. Paint over it in Aseprite, then choose it here.");
            },
            cancellationToken);

    private static string Count(int count, string what) => count == 1 ? $"1 {what}" : $"{count} {what}s";

    private Task ShowAsync(Func<CancellationToken, Task<Result<OwnHeader>>> useAsync, CancellationToken cancellationToken)
    {
        var before = Saving; // The load too, so what it read is there to keep if this fails.
        return Saving = GuardAsync(
            async token =>
            {
                await before;
                if (!(await useAsync(token)).TryGetValue(out var own, out var error))
                {
                    ReportError(error);
                    return;
                }

                (Own, Choice) = (own, HeaderChoice.Own);
                ReportSuccess("It's behind the header now. DAORework keeps its own copy, so your file isn't changed.");
            },
            cancellationToken);
    }

    // Each save waits for the one before and saves the latest pick, so quick picks keep the last one.
    private void Keep()
    {
        var before = Saving;
        Saving = GuardAsync(
            async token =>
            {
                await before;
                var saved = await Task.Run(() => setHeader.ExecuteAsync(Choice, Colours, token), token);
                if (saved.Error is { } error)
                {
                    ReportError(error);
                    return;
                }

                ReportStatus(string.Empty); // An earlier pick's error is over.
            },
            CancellationToken.None);
    }
}
