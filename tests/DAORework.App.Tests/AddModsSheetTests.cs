using System.IO.Abstractions.TestingHelpers;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.ViewModels;
using DAORework.Core.Common;
using DAORework.Core.Mods;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>The <i>Add mods</i> sheet (ADR-0066 §3, M10): new downloads ticked, what each one is, and one button.</summary>
public sealed class AddModsSheetTests : IDisposable
{
    private static readonly string _downloads = MockUnixSupport.Path(@"C:\Users\Me\Downloads");
    private static readonly string _hairPack = Path.Combine(_downloads, "Hair Pack.zip");

    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public AddModsSheetTests()
    {
        _scenario = new ModsTabScenario(_host);
        _host.KnownFolders.Downloads = _downloads;
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task EveryNewDownload_IsTicked_AndAddedOff_AndNotOfferedAgain()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        var add = await OfferAsync(viewModel, Path.Combine(_downloads, "Blue Hair-1-1-0.zip"), ("blue.erf", "x"));
        _scenario.SaveZip(Path.Combine(_downloads, "Red Hair-2-1-0.zip"), ("red.erf", "x"));
        await add.Downloads.LookAsync(TestContext.Current.CancellationToken);
        Assert.Equal("Add mods (2 new)", add.ButtonLabel);

        await add.OpenCommand.ExecuteAsync(null);
        window.UpdateLayout();

        Assert.All(add.Rows, r => Assert.True(r.IsTicked));
        Assert.All(add.Rows, r => Assert.Equal("New: not in your Library or your game.", r.Line));
        Assert.Equal("Add 2 mods", add.AddLabel);
        Assert.True(Named<TextBlock>(window, "DropHint").IsEffectivelyVisible);
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<Button>(), b => b.Name == "ManageInsteadButton" && b.IsEffectivelyVisible);
        Screenshots.Save(window, "add-mods");

        await add.AddCommand.ExecuteAsync(null);

        Assert.False(add.IsOpen);
        Assert.Equal(["Blue Hair", "Red Hair"], viewModel.Library.Mods.Select(m => m.Title).Order());
        Assert.All(viewModel.Library.Mods, m => Assert.False(m.IsActive));
        Assert.Equal("Add mods", add.ButtonLabel);
        await add.OpenCommand.ExecuteAsync(null);
        Assert.Equal("Nothing new in your downloads.", add.NothingNew);
    }

    [AvaloniaFact]
    public async Task OneThatLooksInTheGameAlready_IsUnticked_SaysSo_AndCanBeManagedInstead()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await FindErfInTheGameAsync(viewModel);
        var add = await OfferAsync(viewModel, _hairPack, ("hair.erf", "ERF"));

        await add.OpenCommand.ExecuteAsync(null);
        window.UpdateLayout();

        var row = Assert.Single(add.Rows);
        Assert.False(row.IsTicked);
        Assert.Equal("Hair Pack looks like Old Hair, which is already in your game.", row.Line);
        Assert.True(Named<Button>(window, "ManageInsteadButton").IsEffectivelyVisible);
        Assert.False(add.AddCommand.CanExecute(null));
        Assert.Equal("Add", add.AddLabel);
        Screenshots.Save(window, "add-mods-held");

        await add.ManageInsteadCommand.ExecuteAsync(row);

        Assert.DoesNotContain(viewModel.Library.Mods, m => m.Title == "Hair Pack"); // The game's own copy is managed in its place.
        Assert.Empty(add.Downloads.Rows);
        await add.Downloads.LookAsync(TestContext.Current.CancellationToken);
        Assert.Empty(add.Downloads.Rows); // Answered for, so not offered again.
    }

    [AvaloniaFact]
    public async Task WhatIsLeftUnticked_StaysNew_AndClosingAddsNothing()
    {
        var (_, viewModel) = await _scenario.OpenAsync();
        await FindErfInTheGameAsync(viewModel);
        var add = await OfferAsync(viewModel, _hairPack, ("hair.erf", "ERF"));
        _scenario.SaveZip(Path.Combine(_downloads, "Blue Eyes.zip"), ("eyes.erf", "ERF eyes"));

        await add.OpenCommand.ExecuteAsync(null);
        add.CloseCommand.Execute(null);
        Assert.Empty(viewModel.Library.Mods);
        Assert.Equal(2, add.Downloads.Rows.Count);

        await add.OpenCommand.ExecuteAsync(null);
        await add.AddCommand.ExecuteAsync(null);

        Assert.Equal("Blue Eyes", Assert.Single(viewModel.Library.Mods).Title);
        Assert.Equal("Hair Pack", Assert.Single(add.Downloads.Rows).Title);
    }

    [AvaloniaFact]
    public async Task OneLikeAModInTheLibrary_TickedAnyway_IsAdded_AndLeaves()
    {
        var (_, viewModel) = await _scenario.OpenAsync();
        await _scenario.ImportAsync(viewModel, MockUnixSupport.Path(@"C:\Users\Me\Mods\Hair Pack.zip"), ("hair.erf", "ERF"));
        var add = await OfferAsync(viewModel, Path.Combine(_downloads, "Hair Pack v2.zip"), ("hair.erf", "ERF, new"));
        await add.OpenCommand.ExecuteAsync(null);
        var row = Assert.Single(add.Rows);
        Assert.Equal("Hair Pack v2 looks like Hair Pack, which is already in your Library.", row.Line);
        Assert.False(row.CanManage);

        row.IsTicked = true;
        Assert.Equal("Add 1 mod", add.AddLabel);
        await add.AddCommand.ExecuteAsync(null);

        Assert.Equal(2, viewModel.Library.Mods.Count);
        await add.Downloads.LookAsync(TestContext.Current.CancellationToken);
        Assert.Empty(add.Downloads.Rows);
    }

    [AvaloniaFact]
    public async Task OneThatCantBeAdded_IsOfferedAgain_AndTheRestGoIn()
    {
        var (_, viewModel) = await _scenario.OpenAsync();
        var add = await OfferAsync(viewModel, Path.Combine(_downloads, "Blue Hair-1-1-0.zip"), ("blue.erf", "x"));
        var broken = Path.Combine(_downloads, "Red Hair-2-1-0.zip");
        _scenario.SaveZip(broken, ("red.erf", "x"));
        await add.OpenCommand.ExecuteAsync(null);
        _host.FileSystem.AddFile(broken, new MockFileData("not a zip any more"));

        await add.AddCommand.ExecuteAsync(null);

        Assert.Equal("Blue Hair", Assert.Single(viewModel.Library.Mods).Title);
        Assert.Equal("Red Hair", Assert.Single(add.Downloads.Rows).Title);
    }

    [AvaloniaFact]
    public async Task NotThisOne_SetsItAside_ForGood()
    {
        var (_, viewModel) = await _scenario.OpenAsync();
        var add = await OfferAsync(viewModel, Path.Combine(_downloads, "Blue Hair-1-1-0.zip"), ("blue.erf", "x"));
        await add.OpenCommand.ExecuteAsync(null);

        await add.NotThisOneCommand.ExecuteAsync(add.Rows.Single());

        Assert.Empty(add.Rows);
        await add.Downloads.LookAsync(TestContext.Current.CancellationToken);
        Assert.Empty(add.Downloads.Rows);
        Assert.True(_host.FileSystem.File.Exists(Path.Combine(_downloads, "Blue Hair-1-1-0.zip"))); // Only set aside.
    }

    [AvaloniaFact]
    public async Task FilesFromAnywhereElse_AreLookedAtFirst_AndTheSheetMakesWay()
    {
        var (_, viewModel) = await _scenario.OpenAsync();
        var add = viewModel.ModsTab.AddMods;
        var elsewhere = MockUnixSupport.Path(@"D:\Kept\Blue Eyes.zip");
        _scenario.SaveZip(elsewhere, ("eyes.erf", "x"));
        await add.OpenCommand.ExecuteAsync(null);
        Assert.Equal("DAORework isn't looking in your downloads. Settings, New downloads, can turn that on.", add.NothingNew);
        _host.Picker.Enqueue(elsewhere);

        await add.ChooseFilesCommand.ExecuteAsync(null);

        Assert.False(add.IsOpen);
        Assert.Equal("Blue Eyes", Assert.Single(viewModel.Library.Mods).Title);
    }

    [AvaloniaFact]
    public async Task HomesNextMove_AndModsButton_OpenTheSheet()
    {
        var (window, viewModel) = await _scenario.OpenAsync(seedInstall: false);
        Assert.Equal(NextMoveKind.AddMods, viewModel.ModsTab.NextMove.Kind);
        await viewModel.ModsTab.NextMove.TakeCommand.ExecuteAsync(null);
        Assert.True(viewModel.ModsTab.AddMods.IsOpen);
        viewModel.ModsTab.AddMods.CloseCommand.Execute(null);

        ModsTabScenario.Show<Views.LibraryPanel>(window);
        var button = Named<Button>(window, "ImportFileButton");
        button.Command!.Execute(button.CommandParameter);
        Assert.True(viewModel.ModsTab.AddMods.IsOpen);
    }

    [AvaloniaFact]
    public async Task AtTheSmallestWindow_TheButtonsStillShow_AndTheRestScrolls()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        var add = await OfferAsync(viewModel, Path.Combine(_downloads, "Blue Hair-1-1-0.zip"), ("blue.erf", "x"));
        foreach (var name in new[] { "Red Hair-2-1-0", "Green Hair-3-1-0", "Long Hair-4-1-0" })
        {
            _scenario.SaveZip(Path.Combine(_downloads, name + ".zip"), (name + ".erf", "x"));
        }

        (window.Width, window.Height) = (720, 480); // The window's least size.
        await add.OpenCommand.ExecuteAsync(null);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();

        var card = Named<Control>(window, "AddModsCard");
        Assert.True(new Rect(window.ClientSize).Contains(new Rect(card.TranslatePoint(default, window)!.Value, card.Bounds.Size)));
        var body = Named<ScrollViewer>(window, "AddModsBody");
        Assert.True(((Control)body.Content!).Bounds.Height > body.Bounds.Height); // The rest scrolls, under the buttons.
    }

    private static T Named<T>(Window window, string name)
        where T : Control => window.GetVisualDescendants().OfType<T>().First(c => c.Name == name);

    /// <summary>Turns <i>New downloads</i> on, then saves a download of <paramref name="files"/> at <paramref name="path"/>, and looks.</summary>
    private async Task<AddModsViewModel> OfferAsync(MainWindowViewModel viewModel, string path, params (string Name, string Content)[] files)
    {
        var add = viewModel.ModsTab.AddMods;
        await add.Downloads.Settings.TurnOnCommand.ExecuteAsync(null);
        _scenario.SaveZip(path, files);
        await add.Downloads.LookAsync(TestContext.Current.CancellationToken);
        return add;
    }

    /// <summary>Puts a mod in the game that a download of <c>hair.erf</c> looks like.</summary>
    private async Task FindErfInTheGameAsync(MainWindowViewModel viewModel)
    {
        _host.FileSystem.AddFile(Path.Combine(GamePaths.OverrideDirectory(_scenario.DocumentsDirectory), "Old Hair", "hair.erf"), new MockFileData("ERF"));
        await viewModel.HandInstalled.ScanCommand.ExecuteAsync(null);
    }
}
