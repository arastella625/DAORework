using System.IO.Abstractions.TestingHelpers;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using Xunit;

namespace DAORework.App.Tests;

/// <summary><i>Arrange</i> as ADR-0066 §3 has it: only the mods whose order changes a file, with their pictures, the rest a click away.</summary>
public sealed class ArrangeScreenTests : IDisposable
{
    private static readonly string _downloads = MockUnixSupport.Path(@"C:\Users\Me\Downloads");

    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public ArrangeScreenTests()
    {
        _scenario = new ModsTabScenario(_host);
    }

    private static ThemeSwitcher Switcher => ((App)Avalonia.Application.Current!).Themes; // The headless host runs App.

    public void Dispose()
    {
        Switcher.Apply(AppThemes.Default);
        _host.Dispose();
    }

    [AvaloniaFact]
    public async Task OnlyModsThatShareAFile_AreListed_AndTheRestAClickAway()
    {
        var (window, arrange) = await OpenAsync();

        Assert.Equal(["Red Hair", "Blue Hair"], arrange.Shown.Select(r => r.Name));
        Assert.All(arrange.Shown, row => Assert.NotNull(row.Mod));
        Assert.Equal(2, Named<ItemsControl>(window, "Order").GetVisualDescendants().OfType<ModThumb>().Count(t => t.IsEffectivelyVisible)); // Each with its picture.
        Assert.Equal("1 more mod is on. It changes no file another mod does, so its place makes no difference.", Named<TextBlock>(window, "OthersLine").Text);
        var others = Named<Button>(window, "ShowOthersButton");
        Assert.Equal("Show it", others.Content);
        Assert.False(Named<TintedMask>(window, "NoneSharePicture").IsVisible);

        others.Command!.Execute(null);
        Assert.Equal(["Red Hair", "Lips", "Blue Hair"], arrange.Shown.Select(r => r.Name));
        Assert.Equal("Show only mods that share files", others.Content);
        Assert.Equal("1 of these changes no file another mod does, so its place makes no difference.", Named<TextBlock>(window, "OthersLine").Text);
        Screenshots.Save(window, "arrange-only-shared");
    }

    [AvaloniaFact]
    public async Task UpAndDown_GoPastAModThatIsntListed()
    {
        var (_, arrange) = await OpenAsync();
        var order = arrange.LoadOrder;

        await arrange.MoveUpCommand.ExecuteAsync(arrange.Shown[1]);
        Assert.Equal(["1. Blue Hair", "2. Red Hair", "3. Lips"], order.Order.Select(r => r.Label));
        Assert.Equal(["Blue Hair", "Red Hair"], arrange.Shown.Select(r => r.Name));
        Assert.True(order.IsReordered);

        await arrange.MoveDownCommand.ExecuteAsync(arrange.Shown[0]); // Just past Red Hair.
        Assert.Equal(["1. Red Hair", "2. Blue Hair", "3. Lips"], order.Order.Select(r => r.Label));

        // The first can't go up, nor the last down.
        await arrange.MoveUpCommand.ExecuteAsync(arrange.Shown[0]);
        await arrange.MoveDownCommand.ExecuteAsync(arrange.Shown[1]);
        Assert.Equal(["1. Red Hair", "2. Blue Hair", "3. Lips"], order.Order.Select(r => r.Label));

        await order.ResetCommand.ExecuteAsync(null);
        await arrange.MoveDownCommand.ExecuteAsync(arrange.Shown[0]); // Past Lips, which isn't listed, and Blue Hair.
        Assert.Equal(["1. Lips", "2. Blue Hair", "3. Red Hair"], order.Order.Select(r => r.Label));
    }

    [AvaloniaFact]
    public async Task ADrop_LandsBetweenTheModsItFallsBetween_WhateverIsHidden()
    {
        var (_, arrange) = await OpenAsync(); // Red Hair, Lips (hidden), Blue Hair.
        var (red, blue) = (arrange.Shown[0], arrange.Shown[1]);

        Assert.Equal(2, arrange.PlaceFor(red, 2)); // Below Blue Hair: the bottom.
        Assert.Equal(0, arrange.PlaceFor(red, 1)); // Beside itself: no move past Lips.
        Assert.Equal(0, arrange.PlaceFor(red, 0));
        Assert.Equal(0, arrange.PlaceFor(blue, 0)); // Above Red Hair.
        Assert.Equal(2, arrange.PlaceFor(blue, 1)); // Above itself: no move.
        Assert.Equal(2, arrange.PlaceFor(blue, 2));
    }

    [AvaloniaFact]
    public async Task WithNoFileShared_ItSaysSo_WithTheKeysInTheirLocks()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await _scenario.ImportAsync(viewModel, Path.Combine(_downloads, "Eyes.zip"), ("eyes.dds", "eyes"));
        await _scenario.ImportAsync(viewModel, Path.Combine(_downloads, "Nails.zip"), ("nails.dds", "nails"));
        await _scenario.ActivateAsync(viewModel, "Eyes");
        await _scenario.ActivateAsync(viewModel, "Nails");
        ModsTabScenario.Show<LoadOrderPanel>(window);
        window.UpdateLayout();

        Assert.Empty(viewModel.ModsTab.Arrange.Shown);
        Assert.True(Named<TintedMask>(window, "NoneSharePicture").IsEffectivelyVisible);
        Assert.Equal("None of the mods that are on change the same file, so their order makes no difference.", Named<TextBlock>(window, "OthersLine").Text);
        Assert.Equal("Show them", Named<Button>(window, "ShowOthersButton").Content);
        Screenshots.Save(window, "arrange-none-shared");

        ModsTabScenario.Show<CombinedFilesPanel>(window);
        window.UpdateLayout();
        Assert.True(Named<TintedMask>(window, "NothingOverlapsPicture").IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public async Task DraggingAModBelowTheLastOne_TakesItPastTheHiddenModToo()
    {
        var (window, arrange) = await OpenAsync(); // Red Hair, Lips (hidden), Blue Hair.
        window.CaptureRenderedFrame(); // A press finds what was drawn last, and the pictures came in after the first layout.
        var grips = window.GetVisualDescendants().OfType<TextBlock>().Where(t => t.Classes.Contains("dragGrip")).ToList();
        var start = grips[0].TranslatePoint(new Point(4, 4), window)!.Value;
        var end = grips[1].TranslatePoint(new Point(4, grips[1].Bounds.Height), window)!.Value + new Point(0, 12);

        window.MouseDown(start, MouseButton.Left);
        window.MouseMove(end);
        window.MouseUp(end, MouseButton.Left);
        await Settle(window, () => arrange.LoadOrder.IsReordered);

        Assert.Equal(["1. Lips", "2. Blue Hair", "3. Red Hair"], arrange.LoadOrder.Order.Select(r => r.Label));
    }

    [AvaloniaFact]
    public async Task EveryMoveButton_SaysWhichModItMoves_AndKeepsTheKeyboardAfterTheMove()
    {
        var (window, arrange) = await OpenAsync();
        var up = Buttons(window, "MoveUpButton")[1];
        Assert.Equal("Move Blue Hair up", AutomationProperties.GetName(up));
        Assert.Equal("Move Red Hair to the bottom", AutomationProperties.GetName(Buttons(window, "MoveToBottomButton")[0]));

        up.Focus(NavigationMethod.Tab);
        up.Command!.Execute(up.CommandParameter);
        await Settle(window, () => arrange.LoadOrder.IsReordered);

        var focused = TopLevel.GetTopLevel(window)!.FocusManager!.GetFocusedElement();
        var now = Assert.IsType<Button>(focused);
        Assert.Equal("MoveUpButton", now.Name);
        Assert.Equal("Blue Hair", ((ArrangeRow)now.DataContext!).Name);
    }

    [AvaloniaFact]
    public async Task TheCrossedBanners_StandBesideAModThatWins_AndAPlainLookHasTheWordsAlone()
    {
        var (window, _) = await OpenAsync();
        var banners = Named<TintedMask>(window, "CrossedBanners");
        Assert.True(banners.IsEffectivelyVisible && banners.Bounds.Width > 0);
        Assert.NotNull(Named<TintedMask>(window, "ArrangePicture").Source);

        Switcher.Apply(AppThemes.Korcari);
        window.UpdateLayout();

        foreach (var picture in new[] { banners, Named<TintedMask>(window, "ArrangePicture") })
        {
            Assert.Null(picture.Source);
            Assert.Equal(0, picture.Bounds.Width); // So the words close up.
        }
    }

    [AvaloniaFact]
    public async Task AFileWhoseCopiesAreTheSame_HasNoBanners()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await _scenario.ImportAsync(viewModel, Path.Combine(_downloads, "Red Hair.zip"), ("hair.dds", "same"));
        await _scenario.ImportAsync(viewModel, Path.Combine(_downloads, "Blue Hair.zip"), ("hair.dds", "same"));
        await _scenario.ActivateAsync(viewModel, "Red Hair");
        await _scenario.ActivateAsync(viewModel, "Blue Hair");
        ModsTabScenario.Show<LoadOrderPanel>(window);
        window.UpdateLayout();

        Assert.True(Assert.Single(viewModel.ModsTab.LoadOrder.Conflicts).SameContent);
        Assert.False(Named<TintedMask>(window, "CrossedBanners").IsVisible);
        Assert.Empty(viewModel.ModsTab.Arrange.Shown); // The order changes nothing for it.
    }

    [AvaloniaFact]
    public async Task AnEmptyLibrary_HasItsBookcase_AndAPlainLookTheWordsAlone()
    {
        var (window, _) = await _scenario.OpenAsync(seedInstall: false);
        ModsTabScenario.Show<LibraryPanel>(window);
        window.UpdateLayout();
        var bookcase = Named<TintedMask>(window, "NoModsYetPicture");
        Assert.True(bookcase.IsEffectivelyVisible && bookcase.Bounds.Width > 0);
        Screenshots.Save(window, "mods-none-yet");

        Switcher.Apply(AppThemes.Korcari);
        window.UpdateLayout();
        Assert.Equal(0, bookcase.Bounds.Height);
    }

    private static async Task Settle(Window window, Func<bool> done)
    {
        for (var i = 0; i < 100 && !done(); i++)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
            Dispatcher.UIThread.RunJobs();
        }

        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    private static T Named<T>(Window window, string name)
        where T : Control => window.GetVisualDescendants().OfType<T>().First(c => c.Name == name);

    private static List<Button> Buttons(Window window, string name) => [.. window.GetVisualDescendants().OfType<Button>().Where(b => b.Name == name)];

    // Red Hair and Blue Hair share hair.dds, Blue Hair's winning; Lips, between them, shares nothing.
    private async Task<(MainWindow Window, ArrangeList Arrange)> OpenAsync()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await _scenario.ImportAsync(viewModel, Path.Combine(_downloads, "Red Hair.zip"), ("hair.dds", "red"));
        await _scenario.ImportAsync(viewModel, Path.Combine(_downloads, "Lips.zip"), ("lips.dds", "lips"));
        await _scenario.ImportAsync(viewModel, Path.Combine(_downloads, "Blue Hair.zip"), ("hair.dds", "blue"));
        foreach (var name in new[] { "Red Hair", "Lips", "Blue Hair" })
        {
            await _scenario.ActivateAsync(viewModel, name);
        }

        ModsTabScenario.Show<LoadOrderPanel>(window);
        window.Height = 900; // Every row in sight.
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs(); // What opening Arrange does next, as the window would before a press.
        return (window, viewModel.ModsTab.Arrange);
    }
}
