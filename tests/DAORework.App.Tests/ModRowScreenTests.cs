using System.IO.Abstractions.TestingHelpers;
using System.IO.Compression;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using SkiaSharp;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>A mod's row (ADR-0050 §2, P2.10-06): its picture, its name, and only what a player needs to see there.</summary>
public sealed class ModRowScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public ModRowScreenTests()
    {
        _scenario = new ModsTabScenario(_host);
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task ARow_ShowsTheModsOwnPicture_AndOneWithoutKeepsItsCrest()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await ImportAsync(viewModel, "Ashen Braids", ("braids.mmh", "model"u8.ToArray()), ("front.png", Picture(800, 600)));
        await ImportAsync(viewModel, "Plain Pack", ("plain.mmh", "other"u8.ToArray()));
        await ImportAsync(viewModel, "Broken Pack", ("broken.mmh", "third"u8.ToArray()), ("front.png", "not a picture"u8.ToArray()));
        await viewModel.Library.RowPictures.FillCommand.ExecutionTask!;
        ModsTabScenario.Show<LibraryPanel>(window);
        window.UpdateLayout();
        Screenshots.Save(window, "mod-rows");

        Assert.Equal(new PixelSize(213, 160), Row(viewModel, "Ashen Braids").Picture!.PixelSize);
        Assert.False(Row(viewModel, "Plain Pack").HasPicture);
        Assert.False(Row(viewModel, "Broken Pack").HasPicture);
        Assert.Single(window.GetVisualDescendants().OfType<Border>(), b => b.Name == "RowPicture" && b.IsEffectivelyVisible);
        Assert.Equal(2, CrestsShown<LibraryPanel>(window)); // A crest is drawn over a picture, so it must be gone there.
    }

    [AvaloniaFact]
    public async Task AModsOwnPicture_HidesItsCrest_OnItsCardAndItsPage()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await ImportAsync(viewModel, "Ashen Braids", ("braids.mmh", "model"u8.ToArray()), ("front.png", Picture(800, 600)));
        await viewModel.Library.RowPictures.FillCommand.ExecutionTask!;
        viewModel.SelectedPage = MainWindowViewModel.ModsPage;
        await viewModel.ModsTab.Layout.ShowCardsCommand.ExecuteAsync(null);
        window.UpdateLayout();
        Assert.Single(window.GetVisualDescendants().OfType<Image>(), image => image.Name == "CardPicture" && image.IsEffectivelyVisible);
        Assert.Equal(0, CrestsShown<LibraryPanel>(window));

        var about = viewModel.ModsTab.Library.About;
        about.OpenCommand.Execute(Row(viewModel, "Ashen Braids"));
        await about.Pictures.ShowCommand.ExecutionTask!;
        window.UpdateLayout();
        Assert.NotNull(about.Pictures.Lead);
        Assert.Equal(0, CrestsShown<AboutModPanel>(window));
    }

    [AvaloniaTheory]
    [InlineData(600, 900)] // Tall: a face near the top would be cut off.
    [InlineData(1600, 500)] // Wide: it still fills the card.
    public async Task ACardsPicture_FillsIt_AndKeepsItsTop(int width, int height)
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await ImportAsync(viewModel, "Ashen Braids", ("braids.mmh", "model"u8.ToArray()), ("front.png", Picture(width, height)));
        await viewModel.Library.RowPictures.FillCommand.ExecutionTask!;
        viewModel.SelectedPage = MainWindowViewModel.ModsPage;
        await viewModel.ModsTab.Layout.ShowCardsCommand.ExecuteAsync(null);
        window.UpdateLayout();
        Screenshots.Save(window, $"card-picture-{width}x{height}");

        var picture = window.GetVisualDescendants().OfType<Image>().Single(image => image.Name == "CardPicture");
        var room = picture.GetVisualParent()!;
        Assert.Equal((0, room.Bounds.Width), (picture.Bounds.Top, picture.Bounds.Width));
        Assert.True(room.Bounds.Width > 150);
        Assert.Equal(128, room.Bounds.Height);
        Assert.Equal(Math.Max(128, room.Bounds.Width * height / width), picture.Bounds.Height, tolerance: 3);
    }

    [AvaloniaFact]
    public async Task ReadingTheLibraryAgain_KeepsARowsPicture()
    {
        var (_, viewModel) = await _scenario.OpenAsync();
        await ImportAsync(viewModel, "Ashen Braids", ("braids.mmh", "model"u8.ToArray()), ("front.png", Picture(800, 600)));
        await viewModel.Library.RowPictures.FillCommand.ExecutionTask!;
        var picture = Row(viewModel, "Ashen Braids").Picture;

        await viewModel.Library.LoadAsync(TestContext.Current.CancellationToken);
        await viewModel.Library.RowPictures.FillCommand.ExecutionTask!;

        Assert.NotNull(picture);
        Assert.Same(picture, Row(viewModel, "Ashen Braids").Picture);
    }

    [AvaloniaFact]
    public async Task TwoModsThatShareAScript_SayTheyCouldBreakQuests_AndNotWhoWins()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await ImportAsync(viewModel, "Camp Tweaks", ("party_base.ncs", "one"u8.ToArray()));
        await ImportAsync(viewModel, "Extra Dog", ("party_base.ncs", "two"u8.ToArray()));
        await _scenario.ActivateAsync(viewModel, "Camp Tweaks");
        await _scenario.ActivateAsync(viewModel, "Extra Dog");
        ModsTabScenario.Show<LibraryPanel>(window);
        window.UpdateLayout();
        Screenshots.Save(window, "mod-rows-could-break-quests");

        Assert.All(viewModel.Library.Mods, m => Assert.True(m.CouldBreakQuests));
        Assert.Equal("wins", Row(viewModel, "Extra Dog").ConflictMark); // Still on its page, under Details.
        var texts = window.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).ToList();
        Assert.Equal(2, texts.Count(t => t.Name == "QuestsMark"));
        Assert.DoesNotContain(texts, t => t.Text is "wins" or "loses" or "override mod");
        Assert.Equal(["party_base.ncs"], viewModel.ModsTab.LoadOrder.Overlaps.Risky.Select(r => r.FileName));

        viewModel.Library.About.OpenCommand.Execute(Row(viewModel, "Camp Tweaks"));
        window.UpdateLayout();
        Assert.True(window.GetVisualDescendants().OfType<Grid>().Single(g => g.Name == "AboutQuests").IsEffectivelyVisible); // Its page says it too.
    }

    [AvaloniaTheory]
    [InlineData(800, 4)]
    [InlineData(4, 800)]
    [InlineData(5000, 1)]
    [InlineData(1, 1)]
    public async Task AVeryThinPicture_IsShownOrLeftOut_AndNeverClosesTheWindow(int width, int height)
    {
        var (_, viewModel) = await _scenario.OpenAsync();

        await ImportAsync(viewModel, "Thin Divider", ("divider.mmh", "model"u8.ToArray()), ("divider.png", Picture(width, height)));
        await viewModel.Library.RowPictures.FillCommand.ExecutionTask!;

        var size = Row(viewModel, "Thin Divider").Picture?.PixelSize ?? new PixelSize(1, 1);
        Assert.InRange(size.Width, 1, 480);
        Assert.InRange(size.Height, 1, 480);
    }

    [AvaloniaFact]
    public async Task ALongName_LeavesItsMarkWhole_InANarrowWindow()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        const string Long = "A Very Long Name For A Mod That Somebody Really Did Upload Once";
        await ImportAsync(viewModel, Long, ("party_base.ncs", "one"u8.ToArray()));
        await ImportAsync(viewModel, "Extra Dog", ("party_base.ncs", "two"u8.ToArray()));
        await _scenario.ActivateAsync(viewModel, Long);
        await _scenario.ActivateAsync(viewModel, "Extra Dog");
        ModsTabScenario.Show<LibraryPanel>(window);
        window.Width = 720;
        window.UpdateLayout();
        Screenshots.Save(window, "mod-rows-narrow");

        foreach (var mark in window.GetVisualDescendants().OfType<TextBlock>().Where(t => t.Name == "QuestsMark" && t.IsEffectivelyVisible))
        {
            var row = mark.FindAncestorOfType<Button>()!;
            Assert.InRange(mark.TranslatePoint(new Point(mark.Bounds.Width, 0), row)!.Value.X, 1, row.Bounds.Width);
        }
    }

    [AvaloniaFact]
    public async Task AProfileWithNoDocumentsFolder_ShowsNoMarks()
    {
        var (_, viewModel) = await _scenario.OpenAsync();
        await ImportAsync(viewModel, "Camp Tweaks", ("party_base.ncs", "one"u8.ToArray()));
        await ImportAsync(viewModel, "Extra Dog", ("party_base.ncs", "two"u8.ToArray()));
        await _scenario.ActivateAsync(viewModel, "Camp Tweaks");
        await _scenario.ActivateAsync(viewModel, "Extra Dog");
        Assert.All(viewModel.Library.Mods, m => Assert.True(m.CouldBreakQuests));

        await viewModel.ModsTab.SelectProfileAsync(null, TestContext.Current.CancellationToken);

        Assert.All(viewModel.Library.Mods, m => Assert.False(m.CouldBreakQuests));
    }

    private static int CrestsShown<TPanel>(Window window)
        where TPanel : Control =>
        window.GetVisualDescendants().OfType<TPanel>().Single(panel => panel.IsEffectivelyVisible)
            .GetVisualDescendants().OfType<TintedMask>().Count(mask => mask.IsEffectivelyVisible);

    private static LibraryModRow Row(MainWindowViewModel viewModel, string title) => viewModel.Library.Mods.Single(m => m.Title == title);

    private static byte[] Picture(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.SlateGray);
        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, 90);
        return png.ToArray();
    }

    private async Task ImportAsync(MainWindowViewModel viewModel, string name, params (string Name, byte[] Content)[] files)
    {
        var path = MockUnixSupport.Path($@"C:\Users\Me\Downloads\{name}.zip");
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (file, content) in files)
            {
                await using var entry = await zip.CreateEntry(file).OpenAsync(TestContext.Current.CancellationToken);
                entry.Write(content);
            }
        }

        _host.FileSystem.AddFile(path, new MockFileData(buffer.ToArray()));
        await viewModel.Library.ImportPathsAsync([path], TestContext.Current.CancellationToken);
        Assert.False(viewModel.Library.IsError, viewModel.Library.StatusMessage);
    }
}
