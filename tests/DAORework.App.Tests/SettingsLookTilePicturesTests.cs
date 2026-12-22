using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using DAORework.App.Tests.Themes;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>
/// A look's tile follows its picture (PR #412's reviews of the owner's answers): one picture put in for another, its
/// sliders and colour as the window shows them, many changes at once, two looks' pictures read at once, and the delete
/// sheet's words about pictures.
/// </summary>
public sealed class SettingsLookTilePicturesTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public SettingsLookTilePicturesTests()
    {
        _scenario = new ModsTabScenario(_host);
    }

    public void Dispose()
    {
        ((App)Avalonia.Application.Current!).Themes.Apply(AppThemes.Default); // The headless host runs App.
        _host.Dispose();
    }

    [AvaloniaFact]
    public async Task OnePictureForAnother_TheTileShowsTheNewOne_AndLetsTheOldOneGo()
    {
        var settings = await OpenOnLookAsync();
        await settings.Looks.MakeYourOwnAsync();
        _host.Picker.Enqueue(DuskFile());
        await settings.Picture.ChooseCommand.ExecuteAsync(null);
        await settings.Looks.Repictured;
        var dusk = Assert.IsAssignableFrom<Bitmap>(Mine(settings).Picture?.Image);
        var duskSize = dusk.PixelSize;

        await settings.Picture.TryOursCommand.ExecuteAsync(null); // The copy keeps its file name: only the picture is new.
        await settings.Looks.Repictured;

        var ours = Assert.IsAssignableFrom<Bitmap>(Mine(settings).Picture?.Image);
        Assert.NotEqual(duskSize, ours.PixelSize); // Our long, low strip.
        Assert.Throws<ObjectDisposedException>(() => dusk.PixelSize); // Freed as soon as the tile let it go.

        settings.Picture.Dim = 95; // Its settings alone: the tile matches the window again, keeping the pixels it has.
        settings.Picture.Blur = 0;
        settings.Picture.FillWindow = false;
        await settings.Picture.Settled; // Saved once they're still, as a drag is.
        await settings.Looks.Repictured;
        Assert.Same(ours, Mine(settings).Picture?.Image);
        Assert.Equal(LookTiles.PictureWidth, ours.PixelSize.Width); // Still there: the blend it had let go, its pixels didn't.
        AssertMatchesTheWindow(Mine(settings).Picture!);
        Assert.Equal((0.95, Stretch.Uniform, null), (Mine(settings).Picture!.Veil, Mine(settings).Picture!.Stretch, Mine(settings).Picture!.Blur));

        settings.Details.PickAccentCommand.Execute("#3BA3D9"); // A new colour tints the picture anew.
        await settings.Details.Saving;
        await settings.Looks.Repictured;
        Assert.NotSame(ours, Mine(settings).Picture?.Image);
        Assert.Throws<ObjectDisposedException>(() => ours.PixelSize);
        AssertMatchesTheWindow(Mine(settings).Picture!);
    }

    [AvaloniaFact]
    public async Task ManyChangesAtOnce_TheLastOneWins_AndANewPictureIsNeverLeftForTheOldOnesPixels()
    {
        var settings = await OpenOnLookAsync();
        await settings.Looks.MakeYourOwnAsync();
        _host.Picker.Enqueue(DuskFile());
        await settings.Picture.ChooseCommand.ExecuteAsync(null);
        await settings.Looks.Repictured;
        var look = settings.Looks.WornLook!;
        var old = Mine(settings).Picture!.Image;

        settings.Looks.Repicture(look, newPicture: true); // Its picture is new; the veil moves before it's read.
        for (var step = 0; step <= 20; step++)
        {
            settings.Looks.Repicture(look with { Background = look.Background! with { Dim = 80 + step } });
        }

        await settings.Looks.Repictured;
        var read = Mine(settings).Picture!.Image;
        Assert.NotSame(old, read); // Read, not the old picture's pixels moved under a new veil.
        Assert.Equal(1.0, Mine(settings).Picture!.Veil); // The last step's: dimmed to 100.

        for (var step = 0; step <= 20; step++)
        {
            settings.Looks.Repicture(look with { Background = look.Background! with { Dim = 80 + step, Tint = 50 + step } }); // Each reads.
        }

        await settings.Looks.Repictured;
        Assert.NotSame(read, Mine(settings).Picture?.Image);
        Assert.Equal(1.0, Mine(settings).Picture!.Veil); // The last step's, though the reads end in any order.

        var shown = Mine(settings).Picture!.Image; // Tinted 70: a read for 60 is overtaken by a veil that keeps these pixels.
        settings.Looks.Repicture(look with { Background = look.Background! with { Dim = 80, Tint = 60 } });
        var reading = settings.Looks.Repictured;
        settings.Looks.Repicture(look with { Background = look.Background! with { Dim = 90, Tint = 70 } });
        await Task.WhenAll(reading, settings.Looks.Repictured);
        Assert.Same(shown, Mine(settings).Picture?.Image);
        Assert.Equal(0.9, Mine(settings).Picture!.Veil, 3);
    }

    [AvaloniaFact]
    public async Task TwoLooksPictures_ReadAtOnce_EachReachesItsTile()
    {
        var settings = await OpenOnLookAsync();
        await settings.Looks.MakeYourOwnAsync();
        _host.Picker.Enqueue(DuskFile());
        await settings.Picture.ChooseCommand.ExecuteAsync(null);
        await settings.Looks.Repictured;
        var first = settings.Looks.WornLook!;
        await settings.Looks.MakeYourOwnAsync();
        await settings.Picture.TryOursCommand.ExecuteAsync(null);
        await settings.Looks.Repictured;
        var second = settings.Looks.WornLook!;
        await settings.LoadAsync(TestContext.Current.CancellationToken);
        var tiles = settings.Looks.Tiles.Where(tile => tile.Own is not null).ToList();
        Assert.All(tiles, tile => Assert.True(tile.HasPicture));

        settings.Looks.Repicture(first, newPicture: true); // Both started before either ends.
        var firstRead = settings.Looks.Repictured;
        settings.Looks.Repicture(second, newPicture: true);
        await Task.WhenAll(firstRead, settings.Looks.Repictured);
        Dispatcher.UIThread.RunJobs();

        Assert.All(settings.Looks.Tiles.Where(tile => tile.Own is not null), tile => Assert.NotSame(tiles.Single(old => old.Id == tile.Id).Picture, tile.Picture));
    }

    [AvaloniaFact]
    public async Task DeleteIt_ForALookWithAPicture_SaysYourOwnPictureFilesArentTouched()
    {
        var settings = await OpenOnLookAsync();
        await settings.Looks.MakeYourOwnAsync();
        await settings.Picture.TryOursCommand.ExecuteAsync(null);

        settings.Looks.DeleteCommand.Execute(null);

        Assert.Equal("Profiles that wore it look the same as the rest. Your own picture files aren't touched.", settings.Looks.Question?.Text);
        settings.Looks.KeepItCommand.Execute(null);
    }

    private static void AssertMatchesTheWindow(LookTilePicture tile)
    {
        var resources = Avalonia.Application.Current!.Resources;
        Assert.Equal(resources[LookPictureLayer.VeilKey], tile.Veil);
        Assert.Equal(resources[LookPictureLayer.StretchKey], tile.Stretch);
        var blur = resources[LookPictureLayer.BlurKey] is BlurEffect window ? window.Radius : 0d;
        Assert.Equal(blur * LookTilePicture.BlurScale, (tile.Blur as IBlurEffect)?.Radius ?? 0d);
    }

    private static LookTile Mine(SettingsPageViewModel settings) => settings.Looks.Tiles.Single(tile => tile.Id == settings.Looks.WornId);

    private string DuskFile()
    {
        var path = Path.Combine(Path.GetDirectoryName(_host.PreferencesFile)!, "dusk.png");
        _host.FileSystem.AddFile(path, new(TestPictures.Dusk()));
        return path;
    }

    private async Task<SettingsPageViewModel> OpenOnLookAsync()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        ModsTabScenario.Show<LookPart>(window);
        return viewModel.Settings;
    }
}
