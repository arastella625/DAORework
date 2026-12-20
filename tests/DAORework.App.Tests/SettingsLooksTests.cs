using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Application.Preferences;
using DAORework.Core.Diagnostics;
using DAORework.Core.Looks;
using DAORework.Core.Preferences;
using Xunit;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>Settings › Look (M7, ADR-0017): the looks as tiles, a look of your own kept as it changes, and a profile's own.</summary>
public sealed class SettingsLooksTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public SettingsLooksTests()
    {
        _scenario = new ModsTabScenario(_host);
    }

    private static ThemeSwitcher Switcher => ((App)Avalonia.Application.Current!).Themes; // The headless host runs App.

    public void Dispose()
    {
        Switcher.Apply(AppThemes.Default);
        _host.Dispose();
    }

    [AvaloniaFact]
    public async Task TheFour_AreTiles_EachByItsOwnBackdrop_AndTheOneOnIsMarked()
    {
        var (window, looks) = await OpenOnLookAsync();

        Assert.Equal(AppThemes.All.Select(theme => theme.Id), looks.Tiles.Select(tile => tile.Id));
        Assert.Equal(AppThemes.Default.Id, looks.WornId);
        Assert.Equal(["Violet and gold", "Plain, with no pictures", "Cool lavender mist", "Iron, leather and bronze"], looks.Tiles.Select(tile => tile.Says));
        var backdrops = Find<ItemsControl>(window, "LookTiles").GetVisualDescendants().OfType<HeaderBackdrop>().ToList();
        Assert.Equal(4, backdrops.Count);
        Assert.Equal([true, false, true, true], backdrops.Select(backdrop => backdrop.Scene is not null)); // Korcari is plain.
        Assert.All(backdrops, backdrop => Assert.False(backdrop.IsDrifting)); // Only the header's drifts.
        Assert.Single(Marked(window));
        Screenshots.Save(window, "settings-look");
    }

    [AvaloniaFact]
    public async Task PressingATile_ChangesTheWindowAtOnce_AndKeepsIt()
    {
        var (window, looks) = await OpenOnLookAsync();

        await looks.PickCommand.ExecuteAsync(looks.Tiles.Single(tile => tile.Id == AppThemes.TheFade.Id));
        Settle(window);

        Assert.Same(AppThemes.TheFade, Switcher.Current);
        Assert.Equal(AppThemes.TheFade.Id, (await PreferencesAsync()).Look);
        Assert.Equal(AppThemes.TheFade.Id, looks.WornId);
        Assert.Single(Marked(window));
        Assert.False(window.GetVisualDescendants().OfType<OwnLookCard>().Single().IsVisible); // Only for a look of your own.
        Screenshots.Save(window, "settings-look-the-fade");
    }

    [AvaloniaFact]
    public async Task MakeYourOwn_StartsFromTheLookThatsOn_AndPutsItOn()
    {
        var (window, looks) = await OpenOnLookAsync();
        await looks.PickCommand.ExecuteAsync(looks.Tiles.Single(tile => tile.Id == AppThemes.BloodAndShadow.Id));

        await looks.MakeYourOwnCommand.ExecuteAsync(null);
        Settle(window);

        var mine = Assert.IsType<Look>(looks.WornLook);
        Assert.Equal(("My look", AppThemes.BloodAndShadow.Id), (mine.Name, mine.BaseTheme));
        Assert.Equal(mine.Id, Switcher.CurrentLookId);
        Assert.Equal(mine.Id, (await PreferencesAsync()).Look);
        Assert.Equal("From Blood and Shadow", looks.Tiles[^1].Says);
        Assert.Equal("My look", Shown<TextBox>(window, "LookName").Text);
        Assert.True(Shown<Control>(window, "NoPictureYet").IsEffectivelyVisible);
        Screenshots.Save(window, "settings-your-look");
    }

    [AvaloniaFact]
    public async Task YourLook_IsKeptAsItChanges_WithNoSaveButton()
    {
        var (window, looks) = await OpenOnLookAsync();
        await looks.MakeYourOwnCommand.ExecuteAsync(null);
        var details = Settings(window).Details;

        details.Name = "Wilds run";
        details.BaseTheme = AppThemes.TheFade;
        details.PickAccentCommand.Execute("#3BA3D9");
        await details.Saving;
        Settle(window);

        var kept = (await _host.Resolve<DAORework.Application.Looks.ListLooks>().ExecuteAsync(new(), TestContext.Current.CancellationToken)).Value.Looks.Single();
        Assert.Equal(("Wilds run", AppThemes.TheFade.Id, "#3BA3D9"), (kept.Name, kept.BaseTheme, kept.Accent));
        Assert.Equal("Wilds run", looks.Tiles[^1].Name);
        Assert.Same(AppThemes.TheFade, Switcher.Current);
        Assert.Equal(kept.Id, Switcher.CurrentLookId);
        Assert.False(details.IsError, details.StatusMessage);
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<Button>(), button => Equals(button.Content, "Save"));
        Screenshots.Save(window, "settings-your-look-kept");
    }

    [AvaloniaFact]
    public async Task ARed_IsRefused_AndTheColourStaysAsItWas()
    {
        var (window, looks) = await OpenOnLookAsync();
        await looks.MakeYourOwnCommand.ExecuteAsync(null);
        var details = Settings(window).Details;

        details.PickAccentCommand.Execute("#C42B1C");
        await details.Saving;
        Settle(window);

        Assert.True(details.IsError);
        Assert.Contains(DiagnosticCodes.LookAccentReserved, details.StatusMessage, StringComparison.Ordinal);
        Assert.True(Shown<TextBlock>(window, "LookStatus").IsEffectivelyVisible);
        Assert.Null(looks.WornLook?.Accent);
    }

    [AvaloniaFact]
    public async Task DeleteIt_AsksOnASheet_KeepItKeepsIt_DeleteItGoesBackToTheFour()
    {
        var (window, looks) = await OpenOnLookAsync();
        await looks.MakeYourOwnCommand.ExecuteAsync(null);
        Settle(window);

        await PressAsync(window, "DeleteLookButton");
        Assert.Equal("Delete My look?", looks.Question?.Title);
        Assert.Equal("Profiles that wore it look the same as the rest. The picture you chose stays where it was.", Shown<TextBlock>(window, "LookQuestionText").Text);
        Screenshots.Save(window, "settings-delete-look");
        await PressAsync(window, "KeepLookButton");
        Assert.Null(looks.Question);
        Assert.Equal(5, looks.Tiles.Count);

        await PressAsync(window, "DeleteLookButton");
        await PressAsync(window, "ConfirmDeleteLookButton", () => looks.Tiles.Count == 4);

        Assert.Null(looks.Question);
        Assert.Null(Switcher.CurrentLookId);
        Assert.Same(AppThemes.Default, Switcher.Current);
        Assert.Equal(AppThemes.Default.Id, looks.WornId);
    }

    [AvaloniaFact]
    public async Task WhileAProfileHasItsOwnLook_ATileChangesThatProfilesAlone()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        var looks = viewModel.Settings.Looks;
        var own = viewModel.Profile.Look;
        await own.ChooseCommand.ExecuteAsync(own.Choices.Single(choice => choice.Id == AppThemes.TheFade.Id));
        Assert.True(own.HasOwnLook);

        await looks.PickCommand.ExecuteAsync(looks.Tiles.Single(tile => tile.Id == AppThemes.BloodAndShadow.Id));

        var preferences = await PreferencesAsync();
        Assert.Equal(AppThemes.BloodAndShadow.Id, preferences.ProfileLooks["Default"]);
        Assert.NotEqual(AppThemes.BloodAndShadow.Id, preferences.Look); // The rest keep theirs.
        Assert.Same(AppThemes.BloodAndShadow, Switcher.Current);
        Assert.Equal(AppThemes.BloodAndShadow.Id, own.SelectedChoice?.Id);
        ModsTabScenario.Show<LookPart>(window);
        Assert.Equal("A look for Default alone", Shown<TextBlock>(window, "ProfileLookTitle").Text);
        Screenshots.Save(window, "settings-look-for-one-profile");
    }

    [AvaloniaFact]
    public async Task SwitchingToAProfileWithItsOwnLook_TheTilesFollow()
    {
        var (_, viewModel) = await _scenario.OpenAsync();
        var own = viewModel.Profile.Look;
        await own.ChooseCommand.ExecuteAsync(own.Choices.Single(choice => choice.Id == AppThemes.Korcari.Id));
        viewModel.Profiles.NewProfileName = "Another run";
        await viewModel.Profiles.CreateProfileCommand.ExecuteAsync(null);

        var presenter = _host.Resolve<LookPresenter>(); // Shows a profile's look as the window picks it (App.axaml.cs).

        await presenter.ShowForProfileAsync("Another run", TestContext.Current.CancellationToken);
        Assert.Equal(AppThemes.Default.Id, viewModel.Settings.Looks.WornId);
        await presenter.ShowForProfileAsync("Default", TestContext.Current.CancellationToken);

        Assert.Equal(AppThemes.Korcari.Id, viewModel.Settings.Looks.WornId);
    }

    private static SettingsPageViewModel Settings(Window window) => ((MainWindowViewModel)window.DataContext!).Settings; // The window is opened with it.

    private static List<Border> Marked(Window window) =>
        window.GetVisualDescendants().OfType<Border>().Where(border => border.Name == "WornTile" && border.IsVisible).ToList();

    private static void Settle(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private async Task<AppPreferences> PreferencesAsync() =>
        (await _host.Resolve<GetPreferences>().ExecuteAsync(new GetPreferencesRequest(), TestContext.Current.CancellationToken)).Value;

    private async Task<(MainWindow Window, LookListViewModel Looks)> OpenOnLookAsync()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        ModsTabScenario.Show<LookPart>(window);
        return (window, viewModel.Settings.Looks);
    }
}
