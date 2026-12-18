using System.IO.Abstractions.TestingHelpers;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Xunit;
using static DAORework.App.Tests.AddModsSheetTests;

namespace DAORework.App.Tests;

/// <summary>The <i>Add mods</i> sheet keeps up while it's open: downloads that arrive, a folder chosen, and what goes wrong.</summary>
public sealed class AddModsKeepsUpTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public AddModsKeepsUpTests()
    {
        _scenario = new ModsTabScenario(_host);
        _host.KnownFolders.Downloads = Downloads;
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task ADownloadThatArrives_WhileItsOpen_ShowsThere_AndTheTicksStay()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        var add = await OfferAsync(_scenario, viewModel, Path.Combine(Downloads, "Blue Hair-1-1-0.zip"), ("blue.erf", "x"));
        await add.OpenCommand.ExecuteAsync(null);
        add.Rows.Single().IsTicked = false;

        _scenario.SaveZip(Path.Combine(Downloads, "Red Hair-2-1-0.zip"), ("red.erf", "x"));
        HomeScenario.FromWindows(window, "Activated"); // Back from the browser.
        await HomeScenario.UntilAsync(() => add.Rows.Count == 2 && !add.IsBusy);

        Assert.False(add.Rows.Single(r => r.Download.Title == "Blue Hair").IsTicked);
        Assert.True(add.Rows.Single(r => r.Download.Title == "Red Hair").IsTicked);
        await add.NotThisOneCommand.ExecuteAsync(add.Rows.Single(r => r.Download.Title == "Blue Hair"));
        await HomeScenario.UntilAsync(() => !add.Downloads.IsBusy && !add.IsBusy);
        Assert.Equal("Add mods (1 new)", add.ButtonLabel); // The row it set aside is the one the downloads hold now.
        Assert.Equal("Red Hair", Assert.Single(add.Rows).Download.Title);
    }

    [AvaloniaFact]
    public async Task ADownloadsFolderChosen_FromTheSheet_IsListedThere()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        var add = viewModel.ModsTab.AddMods;
        await add.Downloads.Settings.TurnOnCommand.ExecuteAsync(null); // Nothing at C:\Users\Me\Downloads.
        await add.OpenCommand.ExecuteAsync(null);
        Assert.True(add.Downloads.IsError);
        await HomeScenario.UntilAsync(() => viewModel.Home.WorthALook.Steps.Any(s => s.Title == "DAORework couldn't look in your downloads"));

        var mine = MockUnixSupport.Path(@"F:\Mine");
        _scenario.SaveZip(Path.Combine(mine, "Blue Hair-1-1-0.zip"), ("blue.erf", "x"));
        _scenario.SaveZip(Path.Combine(mine, "Red Hair-2-1-0.zip"), ("red.erf", "x"));
        _host.Picker.Enqueue(mine);
        await add.Downloads.Settings.ChooseFolderCommand.ExecuteAsync(null);
        await HomeScenario.UntilAsync(() => add.Rows.Count == 2 && !add.IsBusy);

        window.UpdateLayout();
        Assert.Null(add.NothingNew);
        Assert.Equal("Add 2 mods", add.AddLabel);
        await HomeScenario.UntilAsync(() => viewModel.Home.WorthALook.Steps.All(s => s.Title != "DAORework couldn't look in your downloads"));
    }

    [AvaloniaFact]
    public async Task WhatGoesWrong_InTheSheet_IsShownThere()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        var add = await OfferAsync(_scenario, viewModel, Path.Combine(Downloads, "Blue Hair-1-1-0.zip"), ("blue.erf", "x"));
        add.FoundInGame = () => throw new IOException("The disk went away.");

        await add.OpenCommand.ExecuteAsync(null);
        window.UpdateLayout();

        Assert.True(add.IsError);
        Assert.True(Named<TextBlock>(window, "AddModsError").IsEffectivelyVisible);
        Assert.Null(add.NothingNew); // Never "Nothing new" with a download waiting.
    }
}
