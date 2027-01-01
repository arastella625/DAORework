using System.IO.Abstractions.TestingHelpers;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Common;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>The first-run flow (P2.5-07): the first profile is diagnosed at once, and the result is a short list of next steps.</summary>
public sealed class NextStepsScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly byte[] _executable = FixFixtures.Executable();

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task FirstProfile_IsDiagnosed_AndSuggestsThePatchAndDxvk_LeavingTheModsToTheNextStep()
    {
        var (window, viewModel) = await CreateFirstProfileAsync();

        Assert.True(viewModel.Diagnostics.HasReport);
        Assert.Equal(
            [NextStepKind.ApplyLargeAddressAware, NextStepKind.InstallDxvk],
            viewModel.NextSteps.Steps.Select(s => s.Kind));
        Assert.Equal("4 mods are in your game", viewModel.ModsTab.NextMove.Title);
        Assert.Equal(MainWindowViewModel.HomePage, viewModel.SelectedPage);
        Screenshots.Save(window, "21-next-steps");
    }

    [AvaloniaFact]
    public async Task PatchStep_OpensThePlanOnTheFixesTab_AndChangesNothing()
    {
        var (_, viewModel) = await CreateFirstProfileAsync();

        await viewModel.NextSteps.TakeCommand.ExecuteAsync(viewModel.NextSteps.Steps.Single(s => s.Kind == NextStepKind.ApplyLargeAddressAware));

        Assert.Equal(MainWindowViewModel.FixesPage, viewModel.SelectedPage);
        Assert.Equal("Turn on the 4 GB patch", viewModel.Fixes.Change.PlanTitle);
        Assert.True(viewModel.Fixes.Change.IsOpen);
        Assert.Equal(_executable, _host.FileSystem.File.ReadAllBytes(GamePaths.GameExecutable(AppTestHost.InstallDirectory)));
    }

    [AvaloniaFact]
    public async Task Steps_FollowTheReport_ADiagnosisWithoutTheFlagIssueOffersNoPatch()
    {
        _host.FileSystem.AddFile(GamePaths.GameExecutable(AppTestHost.InstallDirectory), new MockFileData(_executable));
        var (_, viewModel) = await CreateFirstProfileAsync(seed: false);

        await viewModel.NextSteps.ShowAsync("Default", [], TestContext.Current.CancellationToken);

        Assert.Single(viewModel.NextSteps.Steps);
        Assert.Equal(NextStepKind.InstallDxvk, viewModel.NextSteps.Steps[0].Kind);
        Assert.True(viewModel.NextSteps.HasContent);
    }

    [AvaloniaFact]
    public async Task EachStep_HasItsIcon_AndAWarningIsAmber()
    {
        var (window, viewModel) = await CreateFirstProfileAsync();
        var steps = viewModel.NextSteps.Steps;
        steps.Clear();
        foreach (var kind in Enum.GetValues<NextStepKind>())
        {
            steps.Add(new NextStep(kind, "A step", "Why it's worth a look.", "Do it"));
        }

        window.UpdateLayout();
        var icons = window.GetVisualDescendants().OfType<NextStepsPanel>().Single().GetVisualDescendants().OfType<KitDrawing>().ToList();

        Assert.Equal(
            [
                ("icon-info@20", Brush("AccentText")), ("icon-info@20", Brush("AccentText")), ("icon-warning@20", Brush("Warning")),
                ("icon-warning@20", Brush("Warning")), ("icon-folder@20", Brush("TextSecondary")), ("icon-search@20", Brush("TextSecondary")),
            ],
            icons.Select(icon => (icon.Mask!, (object?)icon.Tint)));

        object? Brush(string token) => window.FindResource(window.ActualThemeVariant, $"{token}Brush");
    }

    /// <summary>A Steam install whose executable lacks the 4 GB flag, no DXVK, and the realistic install's mods placed by hand.</summary>
    private async Task<(MainWindow Window, MainWindowViewModel ViewModel)> CreateFirstProfileAsync(bool seed = true)
    {
        if (seed)
        {
            _host.SeedRealisticInstall();
            _host.FileSystem.AddFile(GamePaths.GameExecutable(AppTestHost.InstallDirectory), new MockFileData(_executable));
        }

        var viewModel = _host.Resolve<MainWindowViewModel>();
        var window = new MainWindow { DataContext = viewModel };
        window.Show();
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        viewModel.Profiles.NewProfileName = "Default";
        await viewModel.Profiles.CreateProfileCommand.ExecuteAsync(null);
        await viewModel.SelectProfileAsync("Default", TestContext.Current.CancellationToken);
        await viewModel.CheckingGame;
        window.UpdateLayout();
        return (window, viewModel);
    }
}
