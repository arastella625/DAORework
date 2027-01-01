using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Application.Preferences;
using DAORework.Core.Common;
using DAORework.Core.Mods.Combining;
using Xunit;
using static DAORework.App.Tests.HomeScenario;
using static DAORework.App.Tests.WhatItAddsScreenTests;

namespace DAORework.App.Tests;

/// <summary>
/// Tidied names, or the mod's own as a setting, and the line saying why an uncounted mod names nothing (ADR-0069, the
/// owner, 2026-12-19). The XML is made up here.
/// </summary>
public sealed class WhatItAddsNamesScreenTests : IDisposable
{
    private static readonly string[] _asWritten = ["hf_har_braid_long", "hf_har_braid_crown", "hf_hed_freckled", "har_copper, har_ash"];

    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public WhatItAddsNamesScreenTests()
    {
        _scenario = new ModsTabScenario(_host);
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task TheSetting_ShowsThemAsTheModsFilesWriteThem_AndIsRemembered()
    {
        var (window, viewModel) = await OpenWithBraidsAsync(_host, _scenario);
        viewModel.ModsTab.Library.About.CloseCommand.Execute(null);
        ModsTabScenario.Show<ThisWindowPart>(window);
        Settle(window);
        var box = Shown<CheckBox>(window, "NamesAsWrittenBox");
        box.BringIntoView();
        Settle(window);
        Assert.False(box.IsChecked);
        Screenshots.Save(window, "what-it-adds-setting");

        box.IsChecked = true;
        await viewModel.ModsTab.ChargenAdds.Names.Saving;
        viewModel.SelectedPage = MainWindowViewModel.ModsPage;
        OpenSheet(window, viewModel, "Braids");
        Open(window, Kinds(window));

        Assert.Equal(_asWritten, Texts(window, "AddedNamesAsWritten"));
        Assert.Empty(Shown(window, "AddedNames"));
        var saved = await _host.Resolve<GetPreferences>().ExecuteAsync(new GetPreferencesRequest(), TestContext.Current.CancellationToken);
        Assert.True(saved.Value.NamesAsWritten);
        Screenshots.Save(window, "what-it-adds-as-written");

        viewModel.ModsTab.ChargenAdds.Names.AsWritten = false;
        await viewModel.ModsTab.ChargenAdds.Names.Saving;
        Settle(window);
        Assert.Equal(["Braid long", "Braid crown", "Freckled", "Copper, Ash"], Texts(window, "AddedNames"));
    }

    [AvaloniaFact]
    public async Task AChoiceMadeBefore_IsReadAtTheStart()
    {
        await _host.Resolve<SetNamesAsWritten>().ExecuteAsync(asWritten: true, TestContext.Current.CancellationToken);

        var (window, viewModel) = await OpenWithBraidsAsync(_host, _scenario);
        Open(window, Kinds(window));

        Assert.True(viewModel.ModsTab.ChargenAdds.Names.AsWritten);
        Assert.Equal(_asWritten, Texts(window, "AddedNamesAsWritten"));
    }

    [AvaloniaFact]
    public async Task ThePreviewsList_FollowsTheSettingToo()
    {
        var (window, viewModel) = await OpenWithBraidsAsync(_host, _scenario, ("Length/Short/braid.mmh", "short"), ("Length/Long/braid.mmh", "long"));
        viewModel.ModsTab.Library.About.CloseCommand.Execute(null);
        await viewModel.ModsTab.Activation.ActivateCommand.ExecuteAsync(viewModel.Library.Mods.Single(m => m.Title == "Braids"));
        Settle(window);
        Open(window, Kinds(window));

        Assert.Equal(["Braid long", "Braid crown", "Freckled", "Copper, Ash"], Texts(window, "AddedNames"));
        viewModel.ModsTab.ChargenAdds.Names.AsWritten = true;
        Settle(window);
        Assert.Equal(_asWritten, Texts(window, "AddedNamesAsWritten"));
    }

    [AvaloniaFact]
    public async Task AModThatCantBeCounted_SaysWhyItNamesNothing_InPlainWords()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await _scenario.ImportAsync(viewModel, Path.Combine(Downloads, "Braids.zip"), (GamePaths.ChargenMorphFileName, Braids));
        OpenSheet(window, viewModel, "Braids");

        Assert.Equal("Adds to character creation", Shown<TextBlock>(window, "AboutAdds").Text);
        Assert.Equal("DAORework can't name what it adds: it couldn't read your game's own list to see what's new.", Shown<TextBlock>(window, "AboutCantName").Text);
        Screenshots.Save(window, "what-it-adds-cant-name");
    }

    [AvaloniaFact]
    public async Task AModThatIsNamed_HasNoSuchLine()
    {
        var (window, _) = await OpenWithBraidsAsync(_host, _scenario);

        Assert.Empty(Shown(window, "AboutCantName"));
    }

    [AvaloniaFact]
    public async Task AModWithThousandsOfGroups_ShowsTheFirstOnes_AndOneLineForTheRest()
    {
        var groups = string.Concat(Enumerable.Range(1, 4000).Select(i => $"""<g{i}><resource name="n{i}" /></g{i}>"""));
        var (window, viewModel) = await OpenWithBraidsAsync(_host, _scenario);
        await _scenario.ImportAsync(viewModel, Path.Combine(Downloads, "Many Groups.zip"), (GamePaths.ChargenMorphFileName, $"<morph_config><hairs>{groups}</hairs></morph_config>"));
        OpenSheet(window, viewModel, "Many Groups");

        var kind = Assert.Single(Kinds(window));
        Assert.Equal("4000 hairstyles", kind.Header); // The heading keeps the full count.
        Open(window, [kind]);

        Assert.Equal(ChargenMorphNames.MaxGroups, Shown(window, "AddedFor").Count);
        Assert.Equal($"And {4000 - ChargenMorphNames.MaxGroups} more names", Assert.Single(Shown(window, "AddedMore")).Text);
    }
}
