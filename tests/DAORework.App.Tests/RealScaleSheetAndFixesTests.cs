using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using DAORework.App.ViewModels;
using Xunit;
using static DAORework.App.Tests.AddModsSheetTests;
using static DAORework.App.Tests.FixesScreenTests;

namespace DAORework.App.Tests;

/// <summary>The <i>Add mods</i> sheet and Fixes' cards with <see cref="RealScaleLibrary"/>, which had no picture at that size.</summary>
public sealed class RealScaleSheetAndFixesTests : IDisposable
{
    private const int NewOnes = 12;
    private const string Held = "Better Lashes"; // In the library, and off.

    private readonly AppTestHost _host = new();
    private readonly RealScaleScenario _scenario;

    public RealScaleSheetAndFixesTests()
    {
        _scenario = new RealScaleScenario(_host);
        _host.KnownFolders.Downloads = Downloads;
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaTheory]
    [InlineData(960, 860, "real-scale-14-add-mods")]
    [InlineData(720, 480, "real-scale-15-add-mods-smallest")]
    public async Task AddMods_WithManyDownloads_TicksTheNewOnes_AndKeepsItsButtonsInView(double width, double height, string screenshot)
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        window.Width = width;
        window.Height = height;
        var downloads = new ModsTabScenario(_host);
        for (var i = 1; i < NewOnes; i++)
        {
            downloads.SaveZip(Path.Combine(Downloads, $"New Armour {i:00}.zip"), ($"new_armour_{i}.erf", $"new {i}"));
        }

        downloads.SaveZip(Path.Combine(Downloads, Held + ".zip"), ("zevran_kiss_dm_new.cut", "x"));
        var add = await OfferAsync(downloads, viewModel, Path.Combine(Downloads, $"New Armour {NewOnes}.zip"), ("new_armour_12.erf", "new 12"));

        await add.OpenCommand.ExecuteAsync(null);
        window.UpdateLayout();
        Screenshots.Save(window, screenshot);

        Assert.Equal(NewOnes + 1, add.Rows.Count);
        Assert.Equal(Held, Assert.Single(add.Rows, r => !r.IsTicked).Download.Title);
        Assert.Equal($"Add {NewOnes} mods", add.AddLabel);
        foreach (var button in new[] { add.AddLabel, "Cancel" }.Select(label => ShownButton(window, label)))
        {
            var top = button.TranslatePoint(default, window)!.Value.Y;
            Assert.InRange(top, 0, window.Bounds.Height - button.Bounds.Height);
        }
    }

    [AvaloniaFact]
    public async Task Fixes_WithNearlyEveryModOn_ShowsBothCards()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await RealScaleScenario.TurnOnEverythingAsync(viewModel);
        await viewModel.ModsTab.Activation.LeaveOutCommand.ExecuteAsync(null);
        await viewModel.ModsTab.Activation.ApplyCommand.ExecuteAsync(null);
        Assert.False(viewModel.ModsTab.Activation.IsError, viewModel.ModsTab.Activation.StatusMessage);

        await viewModel.CheckingGame;
        viewModel.SelectedPage = MainWindowViewModel.FixesPage;
        window.UpdateLayout();
        Screenshots.Save(window, "real-scale-16-fixes");

        Assert.True(Visible(window, "ApplyLaaButton") || Visible(window, "LaaLocked"));
        Assert.True(Visible(window, "InstallDxvkButton"));
    }

    private static Button ShownButton(Window window, string label) =>
        window.GetVisualDescendants().OfType<Button>().First(b => b.IsEffectivelyVisible && Equals(b.Content, label));
}
