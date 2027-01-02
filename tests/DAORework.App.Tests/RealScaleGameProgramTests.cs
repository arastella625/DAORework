using System.IO.Abstractions.TestingHelpers;
using Avalonia.Headless.XUnit;
using DAORework.App.Views;
using DAORework.Core.Mods.Safety;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>P2.8-09 (ADR-0033 §4): a mod that runs in the game, no longer as placed, on a library the size of the owner's.</summary>
public sealed class RealScaleGameProgramTests : IDisposable
{
    private readonly AppTestHost _host = new();

    public RealScaleGameProgramTests()
    {
        _host.Scanner.Result = new MalwareScan(MalwareScanStatus.NoThreatFound, "No threats found by Defender.");
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task ADllGone_MarksOnlyItsOwnRow_AmongSeventyMods()
    {
        var (window, viewModel) = await new RealScaleScenario(_host).OpenAsync();
        await new ModsTabScenario(_host).ImportAsync(
            viewModel,
            MockUnixSupport.Path(@"C:\Users\Me\Downloads\DAO Lib.zip"),
            ("bin_ship/dinput8.dll", GameProgramScreenTests.Dll()),
            ("bin_ship/DAOLib.ini", "[DAOLib]"));
        var programs = viewModel.ModsTab.Programs;
        await viewModel.ModsTab.Activation.ActivateCommand.ExecuteAsync(viewModel.Library.Mods.Single(m => m.Title == "DAO Lib"));
        programs.IsTrusted = true;
        await programs.ApplyCommand.ExecuteAsync(null);
        Assert.False(programs.IsError, programs.StatusMessage);

        await viewModel.CheckingGame; // It reads the mod's files in the background, and Windows won't change a file that's open.
        _host.FileSystem.File.WriteAllText(Path.Combine(AppTestHost.InstallDirectory, "bin_ship", "DAOLib.ini"), "[DAOLib]\nlog=1");
        await programs.RefreshActiveAsync(TestContext.Current.CancellationToken);
        Assert.All(viewModel.Library.Mods, m => Assert.Null(m.NotInEffect));

        _host.FileSystem.File.Delete(Path.Combine(AppTestHost.InstallDirectory, "bin_ship", "dinput8.dll"));
        await programs.RefreshActiveAsync(TestContext.Current.CancellationToken);

        var marked = Assert.Single(viewModel.Library.Mods, m => m.NotInEffect is not null);
        Assert.Equal("DAO Lib", marked.Title);
        viewModel.ModsTab.Filter.SearchText = "dao lib";
        ModsTabScenario.Show<LibraryPanel>(window);
        Screenshots.Save(window, "real-scale-10-not-in-effect");
    }
}
