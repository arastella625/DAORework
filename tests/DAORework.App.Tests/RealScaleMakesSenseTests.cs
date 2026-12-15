using System.IO.Abstractions.TestingHelpers;
using System.Text;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using DAORework.App.Controls;
using DAORework.App.Tests.Fakes;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Common;
using SkiaSharp;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>
/// 0.8.0's new screens with <see cref="RealScaleLibrary"/> and two hair mods that came with pictures (Phase 2.10's exit
/// gate): a row's picture and what it adds, the cards, and <i>About this mod</i> with its pictures, among 72 mods.
/// </summary>
public sealed class RealScaleMakesSenseTests : IDisposable
{
    private const string Braids = "Ashen Braids";
    private const string Fringe = "Auburn Fringe";

    private readonly AppTestHost _host = new();

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task TwoHairModsAmongSeventy_ShowTheirPictureAndWhatTheyAdd_InRowsCardsAndTheirPage()
    {
        var (window, viewModel) = await new RealScaleScenario(_host).OpenAsync();
        var braids = Download(Braids, ("braids.mmh", "model"u8.ToArray()), ("readme.txt", "# Ashen Braids\n\nFour braided styles for elves and humans."u8.ToArray()), (GamePaths.ChargenMorphFileName, Encoding.UTF8.GetBytes(MadeUpDownloads.Morph("hm_har_braids"))), ("screenshots/1-front.png", MadeUpDownloads.Picture(1600, 900, SKColors.SlateGray)), ("screenshots/2-side.png", MadeUpDownloads.Picture(1200, 900, SKColors.DarkOliveGreen)));
        var fringe = Download(Fringe, ("fringe.mmh", "other"u8.ToArray()), (GamePaths.ChargenMorphFileName, Encoding.UTF8.GetBytes(MadeUpDownloads.Morph("hm_har_fringe"))), ("fringe.png", MadeUpDownloads.Picture(800, 600, SKColors.Sienna)));

        await viewModel.Library.ImportPathsAsync([braids, fringe], TestContext.Current.CancellationToken);
        Assert.False(viewModel.Library.IsError, viewModel.Library.StatusMessage);
        await viewModel.Library.RowPictures.FillCommand.ExecutionTask!;
        ModsTabScenario.Show<LibraryPanel>(window);
        window.UpdateLayout();
        Screenshots.Save(window, "real-scale-11-rows-with-pictures");

        Assert.All([Row(viewModel, Braids), Row(viewModel, Fringe)], row =>
        {
            Assert.True(row.HasPicture);
            Assert.Equal("Adds 1 hairstyle", row.Adds); // Counted, not "Adds to character creation".
        });

        await viewModel.ModsTab.Layout.ShowCardsCommand.ExecuteAsync(null);
        ModsTabScenario.Show<LibraryPanel>(window);
        window.UpdateLayout();
        Card(window, Row(viewModel, Fringe)).BringIntoView(); // Both cards whole, with their names and switches.
        window.UpdateLayout();
        Screenshots.Save(window, "real-scale-12-cards");

        Assert.True(Named<ItemsControl>(window, "LibraryCards").IsEffectivelyVisible);
        Assert.All([Row(viewModel, Braids), Row(viewModel, Fringe)], row =>
        {
            var picture = Card(window, row).GetLogicalDescendants().OfType<Image>().Single(i => i.Name == "CardPicture");
            Assert.True(picture.IsEffectivelyVisible);
            Assert.NotNull(picture.Source);
        });

        await viewModel.ModsTab.Layout.ShowListCommand.ExecuteAsync(null);

        var about = viewModel.ModsTab.Library.About;
        about.OpenCommand.Execute(Row(viewModel, Braids));
        await about.Pictures.ShowCommand.ExecutionTask!;
        ModsTabScenario.Show<AboutModPanel>(window);
        window.UpdateLayout();
        Screenshots.Save(window, "real-scale-13-about-with-pictures");

        Assert.Equal("Four braided styles for elves and humans.", about.Mod!.Description);
        Assert.NotNull(about.Pictures.Lead);
        Assert.Equal(2, about.Pictures.More.Count);
    }

    private static LibraryModRow Row(MainWindowViewModel viewModel, string title) => viewModel.Library.Mods.Single(m => m.Title == title);

    private static Card Card(MainWindow window, LibraryModRow row) =>
        window.GetLogicalDescendants().OfType<Button>().First(b => b.Name == "CardName" && b.DataContext == row).FindLogicalAncestorOfType<Card>()!;

    private static T Named<T>(MainWindow window, string name)
        where T : Control => window.GetLogicalDescendants().OfType<T>().First(c => c.Name == name);

    private string Download(string name, params (string Name, byte[] Content)[] files)
    {
        var path = MockUnixSupport.Path($@"C:\Users\Me\Downloads\{name}.zip");
        MadeUpDownloads.Save(_host.FileSystem, path, files);
        return path;
    }
}
