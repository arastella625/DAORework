using System.IO.Abstractions.TestingHelpers;
using System.Text;
using Avalonia.Headless.XUnit;
using DAORework.App.Tests.Fakes;
using DAORework.App.ViewModels;
using DAORework.App.Views;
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
        var braids = Download(Braids, ("braids.mmh", "model"u8.ToArray()), ("readme.txt", "# Ashen Braids\n\nFour braided styles for elves and humans."u8.ToArray()), ("chargenmorphcfg.xml", Morph("hm_har_braids")), ("screenshots/1-front.png", MadeUpDownloads.Picture(1600, 900, SKColors.SlateGray)), ("screenshots/2-side.png", MadeUpDownloads.Picture(1200, 900, SKColors.DarkOliveGreen)));
        var fringe = Download(Fringe, ("fringe.mmh", "other"u8.ToArray()), ("chargenmorphcfg.xml", Morph("hm_har_fringe")), ("fringe.png", MadeUpDownloads.Picture(800, 600, SKColors.Sienna)));

        await viewModel.Library.ImportPathsAsync([braids, fringe], TestContext.Current.CancellationToken);
        Assert.False(viewModel.Library.IsError, viewModel.Library.StatusMessage);
        await viewModel.Library.RowPictures.FillCommand.ExecutionTask!;
        ModsTabScenario.Show<LibraryPanel>(window);
        window.UpdateLayout();
        Screenshots.Save(window, "real-scale-11-rows-with-pictures");

        Assert.All([Row(viewModel, Braids), Row(viewModel, Fringe)], row =>
        {
            Assert.True(row.HasPicture);
            Assert.StartsWith("Adds ", row.Adds, StringComparison.Ordinal);
        });

        await viewModel.ModsTab.Layout.ShowCardsCommand.ExecuteAsync(null);
        ModsTabScenario.Show<LibraryPanel>(window);
        window.UpdateLayout();
        Screenshots.Save(window, "real-scale-12-cards");
        await viewModel.ModsTab.Layout.ShowListCommand.ExecuteAsync(null);

        var about = viewModel.ModsTab.Library.About;
        about.OpenCommand.Execute(Row(viewModel, Braids));
        await about.Pictures.ShowCommand.ExecutionTask!;
        ModsTabScenario.Show<AboutModPanel>(window);
        window.UpdateLayout();
        Screenshots.Save(window, "real-scale-13-about-with-pictures");

        Assert.Equal("Four braided styles for elves and humans.", about.Mod!.Description);
        Assert.Equal(2, about.Pictures.More.Count);
    }

    private static LibraryModRow Row(MainWindowViewModel viewModel, string title) => viewModel.Library.Mods.Single(m => m.Title == title);

    private static byte[] Morph(string hair) => Encoding.UTF8.GetBytes($"""
        <morph_config>
          <hairs>
            <human_male>
              <resource name="hm_har_base" cut="0" />
              <resource name="{hair}" cut="0" />
            </human_male>
          </hairs>
        </morph_config>
        """);

    private string Download(string name, params (string Name, byte[] Content)[] files)
    {
        var path = MockUnixSupport.Path($@"C:\Users\Me\Downloads\{name}.zip");
        MadeUpDownloads.Save(_host.FileSystem, path, files);
        return path;
    }
}
