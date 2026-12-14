using System.IO.Abstractions.TestingHelpers;
using System.IO.Compression;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using SkiaSharp;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>
/// <i>About this mod</i> with what the download came with (P2.10-04, ADR-0049): its pictures, the words of its readme,
/// and a picture that won't decode, named under <i>Details</i>.
/// </summary>
public sealed class AboutModPicturesScreenTests : IDisposable
{
    private static readonly string _download = MockUnixSupport.Path(@"C:\Users\Me\Downloads\Ashen Braids.zip");

    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public AboutModPicturesScreenTests()
    {
        _scenario = new ModsTabScenario(_host);
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task APage_ShowsTheModsOwnPicturesAndWords_AndNamesAPictureThatWontShow()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        SaveDownload(
            _download,
            ("ashen_braids.mmh", "model"u8.ToArray()),
            ("readme.txt", "# Ashen Braids\n\nFour **braided** styles for elves and humans, with [a preview](https://example.invalid).\n\nInstall: drop it in."u8.ToArray()),
            ("screenshots/1-front.png", Picture(1600, 900, SKColors.SlateGray)),
            ("screenshots/2-side.jpg", Picture(1200, 900, SKColors.DarkOliveGreen)),
            ("screenshots/3-broken.png", "not a picture"u8.ToArray()));
        await viewModel.Library.ImportPathsAsync([_download], TestContext.Current.CancellationToken);
        Assert.False(viewModel.Library.IsError, viewModel.Library.StatusMessage);
        var about = viewModel.ModsTab.Library.About;

        about.OpenCommand.Execute(viewModel.Library.Mods.Single());
        await about.Pictures.ShowCommand.ExecutionTask!;
        ModsTabScenario.Show<AboutModPanel>(window);
        Screenshots.Save(window, "about-this-mod-pictures");

        Assert.Equal("Four braided styles for elves and humans, with a preview.", about.Mod!.Description);
        Assert.NotNull(about.Pictures.Lead);
        Assert.True(about.Pictures.Lead!.Size.Width <= 480);
        Assert.Equal(2, about.Pictures.More.Count); // Both that read, small under the lead, to pick the lead from.
        Assert.True(about.Pictures.More[0].IsLead);
        Assert.Equal("1 picture couldn't be shown: 3-broken.png.", about.Pictures.Unreadable);
        Assert.Null(about.Byline); // A readme has no author to name.
    }

    [AvaloniaFact]
    public async Task OpeningAnotherPage_BeforeTheFirstsPicturesHaveLoaded_ShowsOnlyTheSecondMods()
    {
        var (_, viewModel) = await _scenario.OpenAsync();
        var second = MockUnixSupport.Path(@"C:\Users\Me\Downloads\Bright Eyes.zip");
        SaveDownload(
            _download,
            ("1.png", Picture(1600, 900, SKColors.SlateGray)),
            ("2.png", Picture(1600, 900, SKColors.SlateGray)),
            ("3-broken.png", "not a picture"u8.ToArray()));
        SaveDownload(second, ("eyes.png", Picture(400, 300, SKColors.Teal)));
        await viewModel.Library.ImportPathsAsync([_download, second], TestContext.Current.CancellationToken);
        var about = viewModel.ModsTab.Library.About;

        about.OpenCommand.Execute(viewModel.Library.Mods.Single(m => m.Title == "Ashen Braids"));
        var first = about.Pictures.ShowCommand.ExecutionTask!;
        about.OpenCommand.Execute(viewModel.Library.Mods.Single(m => m.Title == "Bright Eyes"));
        await Task.WhenAll(first, about.Pictures.ShowCommand.ExecutionTask!);

        Assert.Equal("Bright Eyes", about.Mod!.Title);
        Assert.Equal(new Avalonia.Size(400, 300), about.Pictures.Lead!.Size);
        Assert.Empty(about.Pictures.More);
        Assert.Null(about.Pictures.Unreadable); // The first mod's broken picture isn't named on the second's page.
    }

    [AvaloniaFact]
    public async Task AddingAPicture_LeadsThePage_AndPickingAnotherLeadsTheRow()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        var mine = MockUnixSupport.Path(@"C:\Users\Me\Pictures\my braids.png");
        SaveDownload(_download, ("1-front.png", Picture(1600, 900, SKColors.SlateGray)), ("2-side.png", Picture(1200, 900, SKColors.DarkOliveGreen)));
        _host.FileSystem.AddFile(mine, new MockFileData(Picture(1000, 1000, SKColors.Maroon)));
        await viewModel.Library.ImportPathsAsync([_download], TestContext.Current.CancellationToken);
        var (about, pictures) = (viewModel.ModsTab.Library.About, viewModel.ModsTab.ModPage.Pictures);
        about.OpenCommand.Execute(viewModel.Library.Mods.Single());
        await about.Pictures.ShowCommand.ExecutionTask!;

        _host.Picker.Enqueue(mine);
        await pictures.AddCommand.ExecuteAsync(about.Mod);
        await about.Pictures.ShowCommand.ExecutionTask!;
        ModsTabScenario.Show<AboutModPanel>(window);
        Screenshots.Save(window, "about-this-mod-add-a-picture");

        Assert.False(pictures.IsError, pictures.StatusMessage);
        Assert.Equal(3, about.Pictures.More.Count);
        Assert.StartsWith("pictures/", about.Mod!.Pictures[0], StringComparison.Ordinal);
        Assert.Equal(new Avalonia.Size(480, 480), about.Pictures.Lead!.Size); // Yours, as the page's small copy.

        var side = window.GetLogicalDescendants().OfType<Button>().First(b => b.Name == "ShowFirstButton" && Equals(b.DataContext, about.Pictures.More[2]));
        side.Focus(NavigationMethod.Tab);
        await pictures.ShowFirstCommand.ExecuteAsync(about.Pictures.More[2]);
        await about.Pictures.ShowCommand.ExecutionTask!;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("2-side.png", viewModel.Library.Mods.Single().Pictures[0]); // The row and its card lead with it too.
        Assert.True(about.Pictures.More.Single(p => p.Path == "2-side.png").IsLead);
        var focused = Assert.IsType<Button>(TopLevel.GetTopLevel(window)!.FocusManager!.GetFocusedElement());
        Assert.Equal(("ShowFirstButton", "2-side.png"), (focused.Name, ((ModPictureThumb)focused.DataContext!).Path)); // The focus stays with the pictures.

        about.BackCommand.Execute(null);
        Assert.Empty(pictures.StatusMessage); // What adding said stays with that mod.
    }

    [AvaloniaFact]
    public async Task ALeadPictureThatWontShow_RingsNoOther_SoAnyCanBePicked()
    {
        var (_, viewModel) = await _scenario.OpenAsync();
        SaveDownload(_download, ("1-broken.png", "not a picture"u8.ToArray()), ("2.png", Picture(400, 300, SKColors.Teal)), ("3.png", Picture(400, 300, SKColors.Tan)));
        await viewModel.Library.ImportPathsAsync([_download], TestContext.Current.CancellationToken);
        var about = viewModel.ModsTab.Library.About;

        about.OpenCommand.Execute(viewModel.Library.Mods.Single());
        await about.Pictures.ShowCommand.ExecutionTask!;

        Assert.Equal(2, about.Pictures.More.Count);
        Assert.DoesNotContain(about.Pictures.More, p => p.IsLead);
    }

    [AvaloniaFact]
    public async Task AModWithNoPictures_KeepsItsCrest()
    {
        var (_, viewModel) = await _scenario.OpenAsync();
        await _scenario.ImportHairPackAsync(viewModel);
        var about = viewModel.ModsTab.Library.About;

        about.OpenCommand.Execute(viewModel.Library.Mods.Single());
        await about.Pictures.ShowCommand.ExecutionTask!;

        Assert.False(about.Pictures.HasPicture);
        Assert.Null(about.Pictures.Unreadable);
        Assert.Null(about.Mod!.Description);
    }

    private static byte[] Picture(int width, int height, SKColor color)
    {
        using var bitmap = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(color);
            using var paint = new SKPaint { Color = SKColors.Wheat };
            canvas.DrawCircle(width / 2f, height / 2f, height / 3f, paint);
        }

        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private void SaveDownload(string path, params (string Name, byte[] Content)[] files)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in files)
            {
                using var entry = zip.CreateEntry(name).Open();
                entry.Write(content);
            }
        }

        _host.FileSystem.AddFile(path, new MockFileData(buffer.ToArray()));
    }
}
