using System.IO.Abstractions.TestingHelpers;
using Avalonia.Headless.XUnit;
using DAORework.App.ViewModels;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Safety;
using DAORework.Core.Profiles;
using Xunit;

namespace DAORework.App.Tests;

/// <summary><i>Remove from Library</i> takes any mod out of the Library, turning it off first when it is on (ADR-0039, P2.6-81).</summary>
public sealed class RemoveModScreenTests : IDisposable
{
    private const string TurnedOffFirst = "It's on, so it's turned off first.";
    private static readonly string _eyes = MockUnixSupport.Path(@"C:\Users\Me\Downloads\Blue Eyes.zip");

    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public RemoveModScreenTests()
    {
        _scenario = new ModsTabScenario(_host);
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task AModThatIsOff_GoesToTheRecycleBin_OnlyOncePressed()
    {
        var (window, viewModel) = await OpenWithTwoModsAsync();
        var remove = viewModel.ModsTab.RemoveMod;

        await remove.PlanRemoveCommand.ExecuteAsync(Row(viewModel, "Hair Pack"));

        Assert.Equal("Remove Hair Pack from your Library", remove.Preview.Title);
        Assert.EndsWith("goes to the Recycle Bin, and comes back when you empty it.", remove.Preview.Summary, StringComparison.Ordinal);
        Assert.Contains("added from Hair Pack.zip", Assert.Single(remove.Preview.Lines), StringComparison.Ordinal);
        Assert.Contains(remove.Preview.Notes, n => n.StartsWith("History can't go back to a time it was on until you put it back from the Recycle Bin", StringComparison.Ordinal));
        Assert.DoesNotContain(TurnedOffFirst, remove.Preview.Notes);
        Assert.True(remove.CanRemove);
        Assert.Equal(2, viewModel.Library.Mods.Count);
        viewModel.ModsTab.Library.About.OpenCommand.Execute(Row(viewModel, "Hair Pack")); // Remove from Library is under Details (ADR-0050 §3).
        viewModel.ModsTab.Library.About.ShowsDetails = true;
        window.UpdateLayout();
        Screenshots.Save(window, "49-remove-from-library");

        await remove.RemoveCommand.ExecuteAsync(null);

        Assert.False(remove.IsError, remove.StatusMessage);
        Assert.StartsWith("Removed Hair Pack from your Library.", remove.StatusMessage, StringComparison.Ordinal);
        Assert.Equal("Blue Eyes", Assert.Single(viewModel.Library.Mods).Title);
        Assert.Equal(2, _host.RecycleBin.Sent.Count);
        Assert.EndsWith(".mod.json", _host.RecycleBin.Sent[0], StringComparison.Ordinal);
        Assert.Null(remove.Preview.Title);
    }

    [AvaloniaFact]
    public async Task AModThatIsOn_IsTurnedOffFirst_AndItsFilesLeaveTheGame()
    {
        var (_, viewModel) = await OpenWithTwoModsAsync();
        await _scenario.ActivateAsync(viewModel, "Hair Pack");
        await _scenario.ActivateAsync(viewModel, "Blue Eyes");
        var remove = viewModel.ModsTab.RemoveMod;

        await remove.PlanRemoveCommand.ExecuteAsync(Row(viewModel, "Hair Pack"));

        Assert.Contains(TurnedOffFirst, remove.Preview.Notes);
        Assert.True(remove.CanRemove);

        await remove.RemoveCommand.ExecuteAsync(null);

        Assert.False(remove.IsError, remove.StatusMessage);
        Assert.Equal("Blue Eyes", Assert.Single(viewModel.Library.Mods).Title);
        Assert.StartsWith("blue-eyes-", Assert.Single(viewModel.ModsTab.Activation.ActiveModIds), StringComparison.Ordinal);
        Assert.Empty(_scenario.DeployedHair());
        Assert.Equal("DDS eyes", _scenario.DeployedContent("blue_eyes.dds"));
    }

    [AvaloniaFact]
    public async Task UndoingTheTurnOff_AsksForTheModBack()
    {
        var (_, viewModel) = await OpenWithTwoModsAsync();
        await _scenario.ActivateAsync(viewModel, "Hair Pack");
        var remove = viewModel.ModsTab.RemoveMod;
        await remove.PlanRemoveCommand.ExecuteAsync(Row(viewModel, "Hair Pack"));
        await remove.RemoveCommand.ExecuteAsync(null);
        var changes = viewModel.ModsTab.Changes;

        await changes.RollBackToCommand.ExecuteAsync(changes.Backups[0]);
        await changes.ConfirmRollbackCommand.ExecuteAsync(null);

        Assert.True(changes.IsError);
        Assert.Contains(DiagnosticCodes.ModUndoNeedsRemovedMod, changes.StatusMessage, StringComparison.Ordinal);
        Assert.Empty(_scenario.DeployedHair());
    }

    [AvaloniaFact]
    public async Task TurningItOnAfterThePreview_ClosesIt_AndRemovesNothing()
    {
        var (_, viewModel) = await OpenWithTwoModsAsync();
        var remove = viewModel.ModsTab.RemoveMod;
        await remove.PlanRemoveCommand.ExecuteAsync(Row(viewModel, "Hair Pack"));

        await _scenario.ActivateAsync(viewModel, "Hair Pack");

        Assert.Null(remove.Preview.Title);
        Assert.False(remove.RemoveCommand.CanExecute(null));
        Assert.Equal(2, viewModel.Library.Mods.Count);
        Assert.Empty(_host.RecycleBin.Sent);
    }

    [AvaloniaFact]
    public async Task AModThatRunsInsideTheGame_AndIsOn_StopsIt()
    {
        var (_, viewModel) = await OpenWithDaoLibAsync();
        await TurnOnDaoLibAsync(viewModel);
        var remove = viewModel.ModsTab.RemoveMod;

        await remove.PlanRemoveCommand.ExecuteAsync(viewModel.Library.Mods.Single());

        Assert.False(remove.CanRemove);
        Assert.Equal("DAO Lib runs inside the game and is on.", Assert.Single(remove.Preview.Problems).Title);
    }

    [AvaloniaFact]
    public async Task AModThatRunsInsideTheGame_TurnedOnUnderThePreview_IsShownAgain_NotRemoved()
    {
        var (_, viewModel) = await OpenWithDaoLibAsync();
        var remove = viewModel.ModsTab.RemoveMod;
        await remove.PlanRemoveCommand.ExecuteAsync(viewModel.Library.Mods.Single());
        Assert.True(remove.CanRemove);

        await TurnOnDaoLibAsync(viewModel);
        await remove.RemoveCommand.ExecuteAsync(null);

        Assert.False(remove.IsError, remove.StatusMessage);
        Assert.Equal("Something changed since you opened this, so here it is again. Nothing was removed.", remove.Preview.Notes[0]);
        Assert.False(remove.CanRemove);
        Assert.Single(viewModel.Library.Mods);
        Assert.Empty(_host.RecycleBin.Sent);
    }

    [AvaloniaFact]
    public async Task PartOfASearchForTheProblemMod_StopsIt()
    {
        var (_, viewModel) = await OpenWithTwoModsAsync();
        await _scenario.ActivateAsync(viewModel, "Hair Pack");
        await _scenario.ActivateAsync(viewModel, "Blue Eyes");
        var search = viewModel.ModsTab.ProblemSearch;
        await search.StartCommand.ExecuteAsync(null);
        await search.ApplyCommand.ExecuteAsync(null);
        Assert.True(search.IsTesting, search.StatusMessage);
        var remove = viewModel.ModsTab.RemoveMod;

        await remove.PlanRemoveCommand.ExecuteAsync(Row(viewModel, "Hair Pack"));

        Assert.False(remove.CanRemove);
        Assert.Contains(remove.Preview.Problems, p => p.Title == "Hair Pack is part of Find the problem mod.");
    }

    [AvaloniaFact]
    public async Task OpeningIt_ClosesATurnOnPreview()
    {
        var (_, viewModel) = await OpenWithTwoModsAsync();
        var activation = viewModel.ModsTab.Activation;
        await activation.ActivateCommand.ExecuteAsync(Row(viewModel, "Blue Eyes"));
        Assert.NotNull(activation.Preview.Title);

        await viewModel.ModsTab.RemoveMod.PlanRemoveCommand.ExecuteAsync(Row(viewModel, "Blue Eyes"));

        Assert.Null(activation.Preview.Title);
    }

    [AvaloniaFact]
    public async Task OnInAnotherProfile_StopsIt()
    {
        var (_, viewModel) = await OpenWithTwoModsAsync();
        await _scenario.ActivateAsync(viewModel, "Hair Pack");
        var other = MockUnixSupport.Path(@"D:\Elsewhere\BioWare\Dragon Age");
        _host.FileSystem.AddDirectory(GamePaths.OverrideDirectory(other));
        viewModel.Profiles.NewProfileName = "Second";
        await viewModel.Profiles.CreateProfileCommand.ExecuteAsync(null);
        var paths = _host.Resolve<ProfilePathsViewModel>();
        await paths.LoadAsync("Second", TestContext.Current.CancellationToken);
        _host.Picker.Enqueue(other);
        await paths.BrowseCommand.ExecuteAsync(ProfilePathKind.Documents);
        await viewModel.SelectProfileAsync("Second", TestContext.Current.CancellationToken);
        var remove = viewModel.ModsTab.RemoveMod;

        await remove.PlanRemoveCommand.ExecuteAsync(Row(viewModel, "Hair Pack"));

        Assert.False(remove.CanRemove);
        Assert.Contains(remove.Preview.Problems, p => p.Title.StartsWith("Hair Pack is on in", StringComparison.Ordinal));
    }

    [AvaloniaFact]
    public async Task OnlyOnePreviewIsOpen_WithTheKeepPreviews()
    {
        var (_, viewModel) = await OpenWithTwoModsAsync();
        await _scenario.ImportAsync(viewModel, MockUnixSupport.Path(@"C:\Users\Me\Downloads\Hair Pack Copy.zip"), ("hair_pack.dds", "DDS hair"));
        var remove = viewModel.ModsTab.RemoveMod;
        var keep = viewModel.ModsTab.KeepCopy;

        await remove.PlanRemoveCommand.ExecuteAsync(Row(viewModel, "Blue Eyes"));
        await keep.PlanKeepCommand.ExecuteAsync(Row(viewModel, "Hair Pack"));

        Assert.Null(remove.Preview.Title);
        Assert.False(remove.CanRemove);

        await remove.PlanRemoveCommand.ExecuteAsync(Row(viewModel, "Blue Eyes"));

        Assert.Null(keep.Preview.Title);
        Assert.NotNull(remove.Preview.Title);
    }

    [AvaloniaFact]
    public async Task Cancel_RemovesNothing()
    {
        var (_, viewModel) = await OpenWithTwoModsAsync();
        var remove = viewModel.ModsTab.RemoveMod;

        await remove.PlanRemoveCommand.ExecuteAsync(Row(viewModel, "Hair Pack"));
        remove.CancelCommand.Execute(null);

        Assert.Null(remove.Preview.Title);
        Assert.Equal(2, viewModel.Library.Mods.Count);
        Assert.Empty(_host.RecycleBin.Sent);
    }

    private static LibraryModRow Row(MainWindowViewModel viewModel, string title) => viewModel.Library.Mods.Single(m => m.Title == title);

    private static async Task TurnOnDaoLibAsync(MainWindowViewModel viewModel)
    {
        var programs = viewModel.ModsTab.Programs;
        await viewModel.ModsTab.Activation.ActivateCommand.ExecuteAsync(viewModel.Library.Mods.Single());
        programs.IsTrusted = true;
        await programs.ApplyCommand.ExecuteAsync(null);
        Assert.False(programs.IsError, programs.StatusMessage);
    }

    private async Task<(Views.MainWindow Window, MainWindowViewModel ViewModel)> OpenWithDaoLibAsync()
    {
        _host.Scanner.Result = new MalwareScan(MalwareScanStatus.NoThreatFound, "No threats found by Defender.");
        var opened = await _scenario.OpenAsync();
        await _scenario.ImportAsync(opened.ViewModel, MockUnixSupport.Path(@"C:\Users\Me\Downloads\DAO Lib.zip"), ("bin_ship/dinput8.dll", GameProgramScreenTests.Dll()));
        return opened;
    }

    private async Task<(Views.MainWindow Window, MainWindowViewModel ViewModel)> OpenWithTwoModsAsync()
    {
        var opened = await _scenario.OpenAsync();
        await _scenario.ImportHairPackAsync(opened.ViewModel);
        await _scenario.ImportAsync(opened.ViewModel, _eyes, ("blue_eyes.dds", "DDS eyes"));
        return opened;
    }
}
