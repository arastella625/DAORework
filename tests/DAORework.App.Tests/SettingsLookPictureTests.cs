using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using DAORework.App.Tests.Themes;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Diagnostics;
using DAORework.Core.Looks;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>A look's own picture under Settings › Look (ADR-0017, M7): choose it, blend it in, take it away.</summary>
public sealed class SettingsLookPictureTests : IDisposable
{
    private const int SettingsTab = MainWindowViewModel.SettingsPage;

    private readonly AppTestHost _host = new();

    private static ThemeSwitcher Switcher => ((App)Avalonia.Application.Current!).Themes; // The headless host runs App.

    private static Avalonia.Controls.IResourceDictionary Resources => Avalonia.Application.Current!.Resources;

    public void Dispose()
    {
        Switcher.Apply(AppThemes.Default);
        _host.Dispose();
    }

    [AvaloniaFact]
    public async Task Choose_AddsThePicture_ShowsItUnderTheVeil_AndNamesTheFloor()
    {
        var (window, looks, picture) = await OpenWithLookAsync();
        _host.Picker.Enqueue(DuskFile());

        await picture.ChooseCommand.ExecuteAsync(null);

        Assert.False(picture.IsError, picture.StatusMessage);
        Assert.True(picture.HasPicture);
        Assert.NotNull(Worn(looks).Background);
        Assert.IsType<WriteableBitmap>(Resources[LookPictureLayer.PictureKey]);
        Assert.InRange(picture.Floor, 1, 100); // The dusk picture's moon is near white, so some veil is needed.
        Assert.Contains($"{picture.Floor}%", picture.FloorNote, StringComparison.Ordinal);
        Assert.True((double)Resources[LookPictureLayer.VeilKey]! >= picture.Floor / 100d);
        window.Height = 1300; // The looks, the editor and the picture's controls in one shot.
        window.UpdateLayout();
        Screenshots.Save(window, "26-settings-look-picture");
    }

    [AvaloniaFact]
    public async Task Choose_Cancelled_ChangesNothing()
    {
        var (_, looks, picture) = await OpenWithLookAsync();

        await picture.ChooseCommand.ExecuteAsync(null); // The fake picker has no answer queued: the user cancelled.

        Assert.False(picture.HasPicture);
        Assert.Null(Worn(looks).Background);
        Assert.Equal(string.Empty, picture.StatusMessage);
    }

    [AvaloniaFact]
    public async Task Choose_AFileThatIsNotAPicture_SaysWhy()
    {
        var (_, _, picture) = await OpenWithLookAsync();
        var path = Path.Combine(Path.GetDirectoryName(_host.PreferencesFile)!, "notes.png");
        _host.FileSystem.AddFile(path, new("not a picture"));
        _host.Picker.Enqueue(path);

        await picture.ChooseCommand.ExecuteAsync(null);

        Assert.True(picture.IsError);
        Assert.Contains(DiagnosticCodes.LookImageUnreadable, picture.StatusMessage, StringComparison.Ordinal);
        Assert.False(picture.HasPicture);
    }

    [AvaloniaFact]
    public async Task Settings_SaveOnceSettled_AndTheVeilIsKeptAtTheFloor()
    {
        var (_, looks, picture) = await OpenWithLookAsync();
        _host.Picker.Enqueue(DuskFile());
        await picture.ChooseCommand.ExecuteAsync(null);

        picture.FillWindow = false;
        picture.Tint = 70;
        picture.Blur = 12;
        picture.Dim = 0;
        await picture.Settled;

        var saved = Worn(looks).Background!; // A picture was chosen above.
        Assert.Equal((BackgroundFit.Fit, 70, 12), (saved.Fit, saved.Tint, saved.Blur));
        Assert.Equal(picture.Floor, saved.Dim); // Asked for no veil; kept at the floor so text stays readable.
        Assert.Equal(Avalonia.Media.Stretch.Uniform, Resources[LookPictureLayer.StretchKey]);
    }

    [AvaloniaFact]
    public async Task AColourPicked_WhileASliderSettles_KeepsTheSlider()
    {
        var (window, looks, picture) = await OpenWithLookAsync();
        var details = ((MainWindowViewModel)window.DataContext!).Settings.Details; // The window is opened with it.
        _host.Picker.Enqueue(DuskFile());
        await picture.ChooseCommand.ExecuteAsync(null);
        var veil = Math.Min(100, Math.Max(picture.Dim, picture.Floor) + 20);
        Assert.NotEqual(picture.Dim, veil);

        picture.Dim = veil; // It saves once the slider has been still a moment.
        details.PickAccentCommand.Execute("#4F8A6E");
        await details.Saving;
        await picture.Settled;

        Assert.Equal(veil, picture.Dim);
        Assert.Equal(veil, Worn(looks).Background!.Dim); // A picture was chosen above.
        Assert.Equal("#4F8A6E", Worn(looks).Accent);
    }

    [AvaloniaFact]
    public async Task Remove_TakesThePictureAway()
    {
        var (_, looks, picture) = await OpenWithLookAsync();
        _host.Picker.Enqueue(DuskFile());
        await picture.ChooseCommand.ExecuteAsync(null);

        await picture.RemoveCommand.ExecuteAsync(null);

        Assert.False(picture.HasPicture);
        Assert.Null(Worn(looks).Background);
        Assert.Null(Resources[LookPictureLayer.PictureKey]);
        Assert.Equal(WornId(looks), Switcher.CurrentLookId); // Still the look, now without its picture.
    }

    // The look made for the test is the one that's on throughout.
    private static Look Worn(LookListViewModel looks) => looks.WornLook ?? throw new InvalidOperationException("No look of the player's own is on.");

    private static string WornId(LookListViewModel looks) => Worn(looks).Id;

    private string DuskFile()
    {
        var path = Path.Combine(Path.GetDirectoryName(_host.PreferencesFile)!, "dusk.png");
        _host.FileSystem.AddFile(path, new(TestPictures.Dusk()));
        return path;
    }

    private async Task<(MainWindow Window, LookListViewModel Looks, LookPictureViewModel Picture)> OpenWithLookAsync()
    {
        var viewModel = _host.Resolve<MainWindowViewModel>();
        var window = new MainWindow { DataContext = viewModel };
        window.Show();
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        var tabs = window.FindControl<TabControl>("Pages") ?? throw new InvalidOperationException("No tab control named Pages.");
        tabs.SelectedIndex = SettingsTab;
        var looks = viewModel.Settings.Looks;
        await looks.MakeYourOwnCommand.ExecuteAsync(null);
        await viewModel.Settings.Picture.Settled;
        viewModel.Settings.Details.PickAccentCommand.Execute("#3BA3D9");
        await viewModel.Settings.Details.Saving;
        ModsTabScenario.Show<LookPart>(window);
        return (window, looks, viewModel.Settings.Picture);
    }
}
