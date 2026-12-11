using System.IO.Abstractions.TestingHelpers;
using System.IO.Compression;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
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
        await ImportAsync(viewModel, "Ashen Braids", ("braids.mmh", "model"u8.ToArray()), ("front.png", Picture()));
        await ImportAsync(viewModel, "Plain Pack", ("plain.mmh", "other"u8.ToArray()));
        await ImportAsync(viewModel, "Broken Pack", ("broken.mmh", "third"u8.ToArray()), ("front.png", "not a picture"u8.ToArray()));
        await viewModel.Library.RowPictures.FillCommand.ExecutionTask!;
        ModsTabScenario.Show<LibraryPanel>(window);
        window.UpdateLayout();
        Screenshots.Save(window, "mod-rows");

        Assert.Equal(RowPicturesViewModel.Width, Row(viewModel, "Ashen Braids").Picture!.PixelSize.Width);
        Assert.False(Row(viewModel, "Plain Pack").HasPicture);
        Assert.False(Row(viewModel, "Broken Pack").HasPicture);
        Assert.Single(window.GetVisualDescendants().OfType<Border>(), b => b.Name == "RowPicture" && b.IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public async Task ReadingTheLibraryAgain_KeepsARowsPicture()
    {
        var (_, viewModel) = await _scenario.OpenAsync();
        await ImportAsync(viewModel, "Ashen Braids", ("braids.mmh", "model"u8.ToArray()), ("front.png", Picture()));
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
    }

    private static LibraryModRow Row(MainWindowViewModel viewModel, string title) => viewModel.Library.Mods.Single(m => m.Title == title);

    private static byte[] Picture()
    {
        using var bitmap = new SKBitmap(800, 600);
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
