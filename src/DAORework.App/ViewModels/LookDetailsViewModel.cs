using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DAORework.App.Themes;
using DAORework.Application.Looks;
using DAORework.Core.Looks;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>
/// A look of the player's own (ADR-0017, MOCK-PASSES M7): its name, the look it starts from and its colour. It saves as
/// each one changes, with no <i>Save</i> button, one save after another so the last change is the one kept. A new
/// start or colour shows at once: the same hue, its shades moved until words on it are easy to read. A red is refused.
/// </summary>
public sealed partial class LookDetailsViewModel : PageViewModel
{
    private readonly UpdateLook _updateLook;
    private readonly LookPresenter _presenter;
    private bool _loading;

    public LookDetailsViewModel(UpdateLook updateLook, LookPresenter presenter, ILogger<LookDetailsViewModel> logger)
        : base(logger)
    {
        _updateLook = updateLook;
        _presenter = presenter;
        BaseTheme = AppThemes.Default;
    }

    /// <summary>Raised after a look is saved, so its tile can show its new name.</summary>
    public event EventHandler<Look>? Saved;

    public IReadOnlyList<AppTheme> Themes { get; } = AppThemes.All;

    /// <summary>Gets colours to start from, as the mock names them. None is a red: red is kept for danger (ADR-0016 rule 3).</summary>
    public IReadOnlyList<AccentSwatch> Swatches { get; } =
    [
        new(string.Empty, "The look's own"), new("#8B5CF6", "Violet"), new("#B9A3FF", "Lavender"), new("#4F8A6E", "Green"),
        new("#3BA3D9", "Blue"), new("#A0703A", "Bronze"), new("#C9A227", "Gold"),
    ];

    /// <summary>Gets the saves started so far, done when the last one has ended.</summary>
    public Task Saving { get; private set; } = Task.CompletedTask;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLook))]
    public partial Look? Look { get; set; }

    [ObservableProperty]
    public partial string Name { get; set; } = string.Empty;

    [ObservableProperty]
    public partial AppTheme BaseTheme { get; set; }

    /// <summary>Gets or sets the colour as <c>#RRGGBB</c>, or empty for the look's own.</summary>
    [ObservableProperty]
    public partial string Accent { get; set; } = string.Empty;

    public bool HasLook => Look is not null;

    public void Edit(Look? look)
    {
        Fill(look);
        ReportSuccess(string.Empty);
    }

    partial void OnNameChanged(string value) => SaveSoon(show: false);

    partial void OnBaseThemeChanged(AppTheme value) => SaveSoon(show: true);

    partial void OnAccentChanged(string value) => SaveSoon(show: true);

    [RelayCommand]
    private void PickAccent(string accent) => Accent = accent;

    // Fills in the fields without saving them: they already are what the look has.
    private void Fill(Look? look)
    {
        _loading = true;
        Look = look;
        Name = look?.Name ?? string.Empty;
        BaseTheme = AppThemes.Find(look?.BaseTheme) ?? AppThemes.Default;
        Accent = look?.Accent ?? string.Empty;
        _loading = false;
    }

    // Takes what's changed now, on the window's thread, so a save that waits for the one before it still writes this
    // look's change, even if the editor has moved on to another look by then.
    private void SaveSoon(bool show)
    {
        if (!_loading && Look is not null)
        {
            var request = new UpdateLookRequest(Look.Id, Name, BaseTheme.Id, Accent.Length == 0 ? null : Accent);
            Saving = SaveAfterAsync(Saving, request, show);
        }
    }

    private async Task SaveAfterAsync(Task before, UpdateLookRequest request, bool show)
    {
        await before;
        await GuardAsync(token => SaveAsync(request, show, token), CancellationToken.None);
    }

    private async Task SaveAsync(UpdateLookRequest request, bool show, CancellationToken token)
    {
        if (request.Name.Trim().Length == 0)
        {
            return; // A name being typed again is kept once it has a letter.
        }

        var result = await Task.Run(() => _updateLook.ExecuteAsync(request, token), token);
        var stillOn = Look?.Id == request.LookId; // A tile, a profile or Make your own may have moved the editor on.
        if (!result.TryGetValue(out var saved, out var error))
        {
            if (stillOn)
            {
                Fill(Look); // Back to what's kept, so a refused colour doesn't hold back every change after it.
                ReportError(error);
            }

            return;
        }

        Saved?.Invoke(this, saved); // Its tile takes the new name, whichever look the editor is on.
        if (!stillOn)
        {
            return; // Showing it now would put it back on the window over the look that's on.
        }

        Look = saved;
        Normalize(saved.Accent);
        if (show)
        {
            await _presenter.ShowAsync(saved.Id, token);
        }

        ReportSuccess(string.Empty); // Saved as it changes, so there's nothing to say.
    }

    // A colour is kept as #RRGGBB in capitals, so a typed #3ba3d9 rings its swatch once it's kept.
    private void Normalize(string? kept)
    {
        if (kept is not null && Accent != kept && string.Equals(Accent, kept, StringComparison.OrdinalIgnoreCase))
        {
            _loading = true;
            Accent = kept;
            _loading = false;
        }
    }
}
