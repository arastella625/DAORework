using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.Tests.Fakes;
using DAORework.App.Tests.Themes;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Application.Abstractions;
using DAORework.Application.Looks;
using DAORework.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>
/// What the owner settled on Settings (PR #412, 2026-12-19): a look of your own shows its own picture, <i>Make your
/// own</i> can't be jammed, <i>Try ours</i> gives a picture, and the bug-report file goes on the desktop.
/// </summary>
public sealed class SettingsAnswersTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public SettingsAnswersTests()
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
    public async Task AnOwnLooksTile_ShowsItsOwnPicture_AndItsStartsBackdropOnlyWithoutOne()
    {
        var (window, settings) = await OpenOnLookAsync();
        await settings.Looks.MakeYourOwnAsync();
        Settle(window);
        Assert.Empty(Pictures(window)); // None yet: its start look's backdrop, as the four show theirs.
        Assert.Equal(4, Backdrops(window).Count(backdrop => backdrop.IsEffectivelyVisible)); // Three of the four, and its own.

        _host.Picker.Enqueue(DuskFile());
        await settings.Picture.ChooseCommand.ExecuteAsync(null);
        await settings.Looks.Repictured;
        Settle(window);

        var mine = settings.Looks.Tiles.Single(tile => tile.Own is not null);
        Assert.True(mine.HasPicture);
        Assert.Single(Pictures(window));
        Assert.Equal(3, Backdrops(window).Count(backdrop => backdrop.IsEffectivelyVisible)); // Korcari's is plain.
        await settings.LoadAsync(TestContext.Current.CancellationToken); // As when the window opens again.
        Assert.True(settings.Looks.Tiles.Single(tile => tile.Own is not null).HasPicture);
        Screenshots.Save(window, "settings-look-own-picture");

        await settings.Picture.RemoveCommand.ExecuteAsync(null);
        await settings.Looks.Repictured;
        Settle(window);
        Assert.False(settings.Looks.Tiles.Single(tile => tile.Own is not null).HasPicture);
        Assert.Empty(Pictures(window));
    }

    [AvaloniaFact]
    public async Task ATilesPicture_ThatCantBeRead_LeavesItsBackdrop()
    {
        var (window, settings) = await OpenOnLookAsync();
        await settings.Looks.MakeYourOwnAsync();
        _host.Picker.Enqueue(DuskFile());
        await settings.Picture.ChooseCommand.ExecuteAsync(null);
        await settings.Looks.Repictured;
        var mine = settings.Looks.Tiles.Single(tile => tile.Own is not null).Own!;
        var copy = Path.Combine(_host.LooksDirectory, mine.Id, mine.Background!.FileName);
        _host.FileSystem.File.WriteAllText(copy, "damaged");

        await settings.LoadAsync(TestContext.Current.CancellationToken);
        Settle(window);

        Assert.False(settings.Looks.Tiles.Single(tile => tile.Own is not null).HasPicture);
        Assert.False(settings.Looks.IsError); // Nothing for the player to do: the window shows it without its picture too.
    }

    [AvaloniaFact]
    public async Task MakeYourOwn_PressedAgainAndAgain_AsksOnce_AndMakesOneLook_AndThenAnother()
    {
        HeldLookStore? held = null;
        using var host = new AppTestHost(services => services.Replace(ServiceDescriptor.Singleton<ILookStore>(
            provider => held = new HeldLookStore(ActivatorUtilities.CreateInstance<JsonLookStore>(provider)))));
        var (window, viewModel) = await new ModsTabScenario(host).OpenAsync();
        ModsTabScenario.Show<LookPart>(window);
        var looks = viewModel.Settings.Looks;
        var button = Shown<Button>(window, "MakeYourOwnButton");

        await PressAsync(window, button, () => looks.Naming.IsAsking);
        looks.Naming.Name = "Wilds run";
        for (var press = 0; press < 20; press++)
        {
            looks.MakeYourOwnCommand.Execute(null); // As a key or another caller would, past the button and the sheet.
        }

        Assert.Equal("Wilds run", looks.Naming.Name); // Still the one sheet: a second would have filled in a name again.
        Assert.False(button.IsEffectivelyEnabled);
        await PressAsync(window, Shown<Button>(window, "MakeItButton")); // Its save waits, as on a slow disk.
        await UntilAsync(() => held!.Saves == 1);
        for (var press = 0; press < 20; press++)
        {
            looks.Naming.MakeItCommand.Execute(null);
            looks.MakeYourOwnCommand.Execute(null);
        }

        Assert.False(looks.Naming.IsAsking);
        Assert.False(button.IsEffectivelyEnabled); // Off while it's made.
        held!.Release();
        await UntilAsync(() => !looks.MakeYourOwnCommand.IsRunning);
        Settle(window);

        Assert.Equal(1, held.Saves);
        Assert.Equal("Wilds run", Assert.Single(await KeptAsync(host)).Name);
        Assert.Equal(5, looks.Tiles.Count);
        Assert.True(button.IsEffectivelyEnabled);
        await looks.MakeYourOwnAsync(); // Several are still yours to make, one a press.
        Assert.Equal(6, looks.Tiles.Count);
        Assert.Equal(2, (await KeptAsync(host)).Count);
    }

    [AvaloniaFact]
    public async Task TryOurs_PutsOurPictureBehindTheLook_AsAPickedOneIs()
    {
        var (window, settings) = await OpenOnLookAsync();
        await settings.Looks.MakeYourOwnAsync();
        Settle(window);

        await PressAsync(window, "TryOurPictureButton", () => settings.Picture.HasPicture);
        await settings.Looks.Repictured;
        Settle(window);

        Assert.False(settings.Picture.IsError, settings.Picture.StatusMessage);
        var mine = settings.Looks.WornLook!;
        Assert.True(_host.FileSystem.File.Exists(Path.Combine(_host.LooksDirectory, mine.Id, mine.Background!.FileName))); // Its own copy.
        Assert.True(settings.Looks.Tiles.Single(tile => tile.Id == mine.Id).HasPicture);
        Assert.True(Shown<Button>(window, "RemovePictureButton").IsEffectivelyVisible); // Taken away like any other.
        Screenshots.Save(window, "settings-try-ours");
    }

    [AvaloniaFact]
    public async Task ReportABug_SavesTheFileOnTheDesktop_WhereverTheShellSaysItIs()
    {
        var desktop = Path.Combine(Path.GetDirectoryName(_host.PreferencesFile)!, "Moved", "Desktop");
        _host.FileSystem.AddDirectory(desktop);
        _host.KnownFolders.Desktop = desktop;
        var (window, check) = await OpenOnTroubleshootingAsync();

        await check.ExportSupportBundleCommand.ExecuteAsync(null);
        Settle(window);

        Assert.False(check.BundleFailed, check.BundleMessage);
        Assert.Equal(desktop, Path.GetDirectoryName(check.BundlePath));
        Assert.Equal("Saved to your desktop. Look through it before you share it.", Shown<TextBlock>(window, "BundleStatus").Text);
        Assert.True(Shown<Expander>(window, "BundleDetails").IsEffectivelyVisible); // Where exactly is behind Details.
    }

    [AvaloniaFact]
    public async Task ReportABug_WithNoDesktopToSaveTo_SavesItInDaoReworksOwnFolder_AndSaysSo()
    {
        _host.KnownFolders.Desktop = Path.Combine(Path.GetDirectoryName(_host.PreferencesFile)!, "Gone");
        var (window, check) = await OpenOnTroubleshootingAsync();

        await check.ExportSupportBundleCommand.ExecuteAsync(null);
        Settle(window);

        Assert.False(check.BundleFailed, check.BundleMessage); // Saved all the same.
        Assert.True(_host.FileSystem.File.Exists(check.BundlePath));
        Assert.False(_host.FileSystem.Directory.Exists(_host.KnownFolders.Desktop)); // Never made.
        Assert.StartsWith("Your desktop couldn't take it, so it's in DAORework's own folder", Shown<TextBlock>(window, "BundleStatus").Text, StringComparison.Ordinal);
    }

    private static List<Image> Pictures(Window window) =>
        [.. Find<ItemsControl>(window, "LookTiles").GetVisualDescendants().OfType<Image>().Where(image => image.Name == "LookPicture" && image.IsEffectivelyVisible)];

    private static List<HeaderBackdrop> Backdrops(Window window) =>
        [.. Find<ItemsControl>(window, "LookTiles").GetVisualDescendants().OfType<HeaderBackdrop>().Where(backdrop => backdrop.Scene is not null)];

    private static void Settle(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private static async Task<IReadOnlyList<Core.Looks.Look>> KeptAsync(AppTestHost host) =>
        (await host.Resolve<ListLooks>().ExecuteAsync(new ListLooksRequest(), TestContext.Current.CancellationToken)).Value.Looks;

    private string DuskFile()
    {
        var path = Path.Combine(Path.GetDirectoryName(_host.PreferencesFile)!, "dusk.png");
        _host.FileSystem.AddFile(path, new(TestPictures.Dusk()));
        return path;
    }

    private async Task<(MainWindow Window, SettingsPageViewModel Settings)> OpenOnLookAsync()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        ModsTabScenario.Show<LookPart>(window);
        return (window, viewModel.Settings);
    }

    private async Task<(MainWindow Window, DiagnosticsPageViewModel Check)> OpenOnTroubleshootingAsync()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        viewModel.SelectedPage = MainWindowViewModel.SettingsPage;
        viewModel.Settings.Part = SettingsPart.Troubleshooting;
        Settle(window);
        return (window, viewModel.Diagnostics);
    }
}
