using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.Tests.Themes;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Application.Looks;
using Xunit;
using static DAORework.App.Tests.ArrangeScenario;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>
/// The owner's answers of 2026-12-20 on PR #412: <i>Make your own</i> asks for a name on a sheet, and a look's tile shows
/// its picture blended as the window blends it.
/// </summary>
public sealed class SettingsNewLookTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public SettingsNewLookTests()
    {
        _scenario = new ModsTabScenario(_host);
    }

    private static Avalonia.Application App => Avalonia.Application.Current!;

    public void Dispose()
    {
        ((App)App).Themes.Apply(AppThemes.Default); // The headless host runs App.
        _host.Dispose();
    }

    [AvaloniaFact]
    public async Task MakeYourOwn_AsksForAName_WithAFreeOneFilledIn_AndCancelMakesNothing()
    {
        var (window, looks) = await OpenOnLookAsync();
        await looks.MakeYourOwnAsync();
        Settle(window); // The keyboard goes to its tile, as it would before a press.

        await PressAsync(window, Shown<Button>(window, "MakeYourOwnButton"), () => looks.Naming.IsAsking);
        Assert.Equal("My look 2", Shown<TextBox>(window, "NewLookName").Text);
        Screenshots.Save(window, "settings-new-look");
        await PressAsync(window, Shown<Button>(window, "CancelNewLookButton"), () => !looks.MakeYourOwnCommand.IsRunning);
        Settle(window);
        Assert.Same(Shown<Button>(window, "MakeYourOwnButton"), Focused(window)); // Where the keyboard was.

        Assert.False(looks.Naming.IsAsking);
        Assert.Equal(5, looks.Tiles.Count);
        Assert.Single(await KeptAsync());
    }

    [AvaloniaFact]
    public async Task MakeIt_RefusesNoNameAndOneInUse_AsTheNameBoxWould_ThenMakesItByTheNameGiven()
    {
        var (window, looks) = await OpenOnLookAsync();
        await looks.MakeYourOwnAsync();
        Settle(window); // The keyboard goes to its tile, as it would before a press.
        await PressAsync(window, Shown<Button>(window, "MakeYourOwnButton"), () => looks.Naming.IsAsking);
        var makeIt = Shown<Button>(window, "MakeItButton");

        looks.Naming.Name = "   ";
        await PressAsync(window, makeIt);
        Assert.Equal("Give it a name of 1 to 40 letters.", Shown<TextBlock>(window, "NewLookProblem").Text);
        looks.Naming.Name = "my LOOK";
        await PressAsync(window, makeIt);
        Assert.Equal("You already have a look called my LOOK. Give this one another name.", Shown<TextBlock>(window, "NewLookProblem").Text);
        Assert.True(looks.Naming.IsAsking);

        looks.Naming.Name = "  Wilds run ";
        Assert.False(Named<TextBlock>(window, "NewLookProblem").IsVisible); // Typing again clears it.
        await PressAsync(window, makeIt, () => looks.Tiles.Count == 6);
        await UntilAsync(() => !looks.MakeYourOwnCommand.IsRunning);
        Settle(window);
        var focused = Assert.IsType<Button>(Focused(window)); // The keyboard goes on to the new look's tile.
        Assert.Equal(("LookTile", looks.WornId), (focused.Name, Assert.IsType<LookTile>(focused.DataContext).Id));

        Assert.Equal("Wilds run", looks.WornLook?.Name);
        Assert.Equal(["My look", "Wilds run"], (await KeptAsync()).Select(look => look.Name).Order());
    }

    /// <summary>Made before the sheet had closed, the keyboard stayed on <i>Make your own</i>, so the next Enter asked again.</summary>
    [AvaloniaFact]
    public async Task MakeIt_DoneAtOnce_StillMovesTheKeyboardToTheNewLook()
    {
        var (window, looks) = await OpenOnLookAsync();
        await PressAsync(window, Shown<Button>(window, "MakeYourOwnButton"), () => looks.Naming.IsAsking);

        looks.Naming.MakeItCommand.Execute(null);
        var made = SpinWait.SpinUntil(
            () =>
            {
                Dispatcher.UIThread.RunJobs(DispatcherPriority.Default); // Only the making: the sheet gives the keyboard back later.
                return !looks.MakeYourOwnCommand.IsRunning;
            },
            TimeSpan.FromSeconds(30));
        Assert.True(made);
        Settle(window);

        var focused = Assert.IsType<Button>(Focused(window));
        Assert.Equal(("LookTile", looks.WornId), (focused.Name, (focused.DataContext as LookTile)?.Id));
    }

    [AvaloniaFact]
    public async Task ALooksTile_BlendsItsPictureAsTheWindowDoes_FromEachOfTheFour()
    {
        var (window, looks) = await OpenOnLookAsync();
        var settings = ((MainWindowViewModel)window.DataContext!).Settings;
        foreach (var theme in AppThemes.All)
        {
            await looks.PickCommand.ExecuteAsync(looks.Tiles.Single(tile => tile.Id == theme.Id));
            await looks.MakeYourOwnAsync($"From {theme.Name}");
            _host.Picker.Enqueue(DuskFile());
            await settings.Picture.ChooseCommand.ExecuteAsync(null);
            await looks.Repictured;
            Dispatcher.UIThread.RunJobs();

            var tile = Assert.IsType<LookTilePicture>(looks.Tiles.Single(each => each.Id == looks.WornId).Picture);
            var shown = Assert.IsAssignableFrom<WriteableBitmap>(App.Resources[LookPictureLayer.PictureKey]);
            Assert.Equal(App.Resources[LookPictureLayer.VeilKey], tile.Veil);
            Assert.Equal(App.Resources[LookPictureLayer.StretchKey], tile.Stretch);
            Assert.Equal(((BlurEffect)App.Resources[LookPictureLayer.BlurKey]!).Radius * LookTilePicture.BlurScale, ((IBlurEffect)tile.Blur!).Radius);
            Assert.True(window.TryFindResource(ThemeTokens.BrushKey("Background"), window.ActualThemeVariant, out var background));
            Assert.Equal(((ISolidColorBrush)background!).Color, ((ISolidColorBrush)tile.Ground).Color); // The veil's colour.
            Assert.Equal(LookTiles.PictureWidth, ((Bitmap)tile.Image).PixelSize.Width);
            var (tileMean, windowMean) = (Mean((WriteableBitmap)tile.Image), Mean(shown));
            Assert.All([tileMean.R - windowMean.R, tileMean.G - windowMean.G, tileMean.B - windowMean.B], off => Assert.InRange(off, -4, 4)); // Tinted alike.
        }

        Settle(window);
        var drawn = Find<ItemsControl>(window, "LookTiles").GetVisualDescendants().ToList();
        var veils = drawn.OfType<Border>().Where(border => border.Name == "LookPictureVeil" && border.IsEffectivelyVisible).ToList();
        Assert.Equal(4, veils.Count);
        Assert.All(veils, veil => Assert.Equal(((LookTile)veil.DataContext!).Picture!.Veil, veil.Opacity));
        Assert.All(veils, veil => Assert.Same(((LookTile)veil.DataContext!).Picture!.Ground, veil.Background));
        Assert.All(drawn.OfType<Image>().Where(image => image.Name == "LookPicture" && image.IsEffectivelyVisible), image => Assert.NotNull(image.Effect)); // Blurred, as the window is.
        Screenshots.Save(window, "settings-look-tiles-blended");
    }

    private static (double R, double G, double B) Mean(WriteableBitmap bitmap)
    {
        using var buffer = bitmap.Lock();
        var bytes = new byte[buffer.RowBytes * buffer.Size.Height];
        Marshal.Copy(buffer.Address, bytes, 0, bytes.Length);
        var (r, g, b, n) = (0d, 0d, 0d, 0);
        for (var y = 0; y < buffer.Size.Height; y++)
        {
            for (var x = 0; x < buffer.Size.Width; x++, n++)
            {
                var at = (y * buffer.RowBytes) + (x * 4);
                (r, g, b) = (r + bytes[at], g + bytes[at + 1], b + bytes[at + 2]);
            }
        }

        return (r / n, g / n, b / n);
    }

    private static void Settle(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private async Task<IReadOnlyList<Core.Looks.Look>> KeptAsync() =>
        (await _host.Resolve<ListLooks>().ExecuteAsync(new ListLooksRequest(), TestContext.Current.CancellationToken)).Value.Looks;

    private string DuskFile()
    {
        var path = Path.Combine(Path.GetDirectoryName(_host.PreferencesFile)!, "dusk.png");
        _host.FileSystem.AddFile(path, new(TestPictures.Dusk()));
        return path;
    }

    private async Task<(MainWindow Window, LookListViewModel Looks)> OpenOnLookAsync()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        ModsTabScenario.Show<LookPart>(window);
        return (window, viewModel.Settings.Looks);
    }
}
