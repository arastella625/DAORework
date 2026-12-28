using System.Globalization;
using System.IO.Abstractions.TestingHelpers;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using Xunit;
using static DAORework.App.Tests.ArrangeScenario;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>History (M6, P2.11-11): one list for mods and fixes, newest first by day, with <i>Show</i> for one kind.</summary>
public sealed class HistoryScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly HomeScenario _home;

    public HistoryScreenTests()
    {
        _home = new HomeScenario(_host);
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task ModsAndFixes_AreOneList_NewestFirst_UnderToday()
    {
        var (window, viewModel) = await OpenOnHistoryAsync();
        var history = viewModel.Home.History;

        var day = Assert.Single(history.Days);
        Assert.Equal("Today", day.Name);
        Assert.Equal(["Turned on 4 GB patch", "Turned on Red Boots", "Turned on Hair Pack"], day.Rows.Select(r => r.Text));
        Assert.Equal([HistoryKind.Fixes, HistoryKind.Mods, HistoryKind.Mods], day.Rows.Select(r => r.Kind));
        Assert.Equal(["Fixes · Just now", "Mods · Just now", "Mods · Just now"], Unders(window)); // Which tab each is from.

        // The newest of each kind undoes it alone; an older one undoes back to before it.
        Assert.Equal(["Undo", "Undo", "Undo to here"], UndoButtons(window).Select(b => b.GetVisualDescendants().OfType<TextBlock>().Single().Text));
        Assert.Equal(day.Rows.Select(r => r.Text), UndoButtons(window).Select(b => (string?)b.GetValue(Avalonia.Automation.AutomationProperties.HelpTextProperty)));
        Assert.Equal([true, false, false], day.Rows.Select(r => r.StartsDay));
        Assert.Equal([false, true, true], Threads(window)); // Each door is joined to the one above it, under its day.
        Assert.All(Doors(window), door => Assert.Equal("mark-shield-applied-barred-door", door.Mark));
        DoorsAreJoined(window);
        Assert.False(Named<Control>(window, "NoChangesYet").IsEffectivelyVisible);
        Screenshots.Save(window, "history-one-list");
    }

    [AvaloniaFact]
    public async Task ItsTop_IsHomesLastChange()
    {
        var (_, viewModel) = await OpenOnHistoryAsync();

        Assert.Equal(viewModel.Home.Last.Text, viewModel.Home.History.Days[0].Rows[0].Text);
        Assert.Equal(viewModel.Home.Last.At, viewModel.Home.History.Days[0].Rows[0].Change.At);
    }

    [AvaloniaTheory]
    [InlineData(1, new[] { "Turned on Red Boots", "Turned on Hair Pack" })]
    [InlineData(2, new[] { "Turned on 4 GB patch" })]
    [InlineData(0, new[] { "Turned on 4 GB patch", "Turned on Red Boots", "Turned on Hair Pack" })]
    public async Task Show_KeepsToOneKind_EachCounted(int choice, string[] shown)
    {
        var (window, viewModel) = await OpenOnHistoryAsync();
        var box = Shown<ComboBox>(window, "HistoryShowBox");
        Assert.Equal(["Everything (3)", "Mods (2)", "Fixes (1)", "Saves (0)"], box.Items.Cast<HistoryShowChoice>().Select(c => c.Label));

        box.SelectedIndex = choice;
        Settle(window);

        Assert.Equal(viewModel.Home.History.ShowChoices[choice], viewModel.Home.History.Show);
        Assert.Equal(shown, viewModel.Home.History.Days.SelectMany(d => d.Rows).Select(r => r.Text));
        Assert.Equal(shown.Length, UndoButtons(window).Count);
        Assert.All(Unders(window), under => Assert.Equal(choice == 0, under.Contains(" · ", StringComparison.Ordinal))); // Its tab, once it's one kind, goes without saying.
    }

    [AvaloniaFact]
    public async Task OneKindAlone_HasNoShow_AndNamesNoTab()
    {
        var (window, viewModel) = await _home.OpenAsync();
        viewModel.SelectedPage = MainWindowViewModel.HistoryPage;
        Settle(window);

        Assert.Equal(["Turned on Hair Pack"], viewModel.Home.History.Days.SelectMany(d => d.Rows).Select(r => r.Text));
        Assert.False(Named<ComboBox>(window, "HistoryShowBox").IsEffectivelyVisible);
        Assert.Equal(["Just now"], Unders(window));
        Screenshots.Save(window, "history-one-kind");
    }

    [AvaloniaFact]
    public async Task TheKeyboard_GoesFromShow_ToEachUndo_InTurn()
    {
        var (window, _) = await OpenOnHistoryAsync();
        var undos = UndoButtons(window);
        Shown<ComboBox>(window, "HistoryShowBox").Focus(NavigationMethod.Tab);

        foreach (var undo in undos)
        {
            ModsListScenario.Press(window, PhysicalKey.Tab);
            Assert.Same(undo, Focused(window)); // The doors and threads are passed by.
        }
    }

    [AvaloniaFact]
    public async Task NoChangesYet_SaysWhatWillShowHere()
    {
        var (window, viewModel) = await _home.OpenAsync(turnedOn: false);
        viewModel.SelectedPage = MainWindowViewModel.HistoryPage;
        Settle(window);

        Assert.True(Shown<Control>(window, "NoChangesYet").IsEffectivelyVisible);
        Assert.False(Named<Control>(window, "ChangesCard").IsEffectivelyVisible);
        Assert.False(Named<ComboBox>(window, "HistoryShowBox").IsEffectivelyVisible);
        Screenshots.Save(window, "history-none-yet");
    }

    [AvaloniaFact]
    public async Task OlderChanges_AreUnderTheirOwnDay()
    {
        var (window, viewModel) = await OpenOnHistoryAsync();
        var (manifest, at) = _host.FileSystem.AllFiles.Where(f => f.EndsWith("manifest.json", StringComparison.Ordinal))
            .Select(f => (Path: f, At: Regex.Match(_host.FileSystem.File.ReadAllText(f), "\"createdAtUtc\": \"([^\"]+)\"").Groups[1].Value))
            .Where(m => m.At.Length > 0).MinBy(m => DateTimeOffset.Parse(m.At, CultureInfo.InvariantCulture)); // Hair Pack's, the first change.
        var json = _host.FileSystem.File.ReadAllText(manifest);
        _host.FileSystem.File.WriteAllText(manifest, json.Replace(at, "2025-11-28T12:00:00+00:00", StringComparison.Ordinal)); // Midday, the same day in any zone.

        await viewModel.ModsTab.Changes.RefreshAsync(TestContext.Current.CancellationToken);
        Settle(window);

        Assert.Equal(["Today", "28 November 2025"], viewModel.Home.History.Days.Select(d => d.Name));
        Assert.Equal("Turned on Hair Pack", Assert.Single(viewModel.Home.History.Days[1].Rows).Text);
        Assert.True(viewModel.Home.History.Days[1].Rows[0].StartsDay);
        Assert.Equal([false, true, false], Threads(window)); // A new day starts without one.
        Screenshots.Save(window, "history-two-days");
    }

    [AvaloniaFact]
    public async Task InEveryLook_TheListReads()
    {
        var (window, _) = await OpenOnHistoryAsync();
        var themes = ((App)Avalonia.Application.Current!).Themes; // The headless host runs App.
        try
        {
            foreach (var look in AppThemes.All)
            {
                themes.Apply(look);
                Settle(window);
                Assert.Equal(3, UndoButtons(window).Count);
                Assert.All(Doors(window), door => Assert.NotNull(door.Source));
                DoorsAreJoined(window);
                Screenshots.Save(window, $"history-{look.Id}");
            }
        }
        finally
        {
            themes.Apply(AppThemes.Default);
        }
    }

    [AvaloniaFact]
    public async Task AtTheSmallestWindow_ShowAndEveryUndoCanBeReached()
    {
        var (window, _) = await OpenOnHistoryAsync();
        (window.Width, window.Height) = (720, 480); // The window's least size.
        Settle(window);

        var client = new Rect(window.ClientSize);
        foreach (var control in UndoButtons(window).Append<Control>(Shown<ComboBox>(window, "HistoryShowBox")))
        {
            var bounds = BoundsIn(window, control);
            Assert.True(bounds.Right <= client.Right && bounds.Left >= 0, $"{control.Name} is at {bounds}.");
        }

        DoorsAreJoined(window);

        Screenshots.Save(window, "history-smallest-window");
    }

    /// <summary>
    /// The doors are 40 across, and under one day each is joined to the next without a gap: a thread runs down from the
    /// door above to its row's edge, and on from there to the top of the door below, however tall either row is.
    /// </summary>
    internal static void DoorsAreJoined(Window window)
    {
        var doors = Doors(window).Select(door => BoundsIn(window, door)).ToList();
        Assert.All(doors, door => Assert.Equal(new Size(40, 40), door.Size));
        var up = ThreadsNamed(window, "HistoryThread");
        var down = ThreadsNamed(window, "HistoryThreadBelow");
        Assert.False(down[^1].IsVisible); // Nothing below the last.
        for (var i = 1; i < doors.Count; i++)
        {
            Assert.True(up[i].IsVisible && down[i - 1].IsVisible);
            Assert.Equal(doors[i - 1].Bottom, down[i - 1].At.Top, 1);
            Assert.Equal(down[i - 1].At.Bottom, up[i].At.Top, 1);
            Assert.Equal(doors[i].Top, up[i].At.Bottom, 1);
        }
    }

    internal static List<string> Unders(Window window) =>
        [.. window.GetVisualDescendants().OfType<TextBlock>().Where(t => t.Name == "HistoryUnder" && t.IsEffectivelyVisible).Select(t => t.Text ?? string.Empty)];

    internal static List<Button> UndoButtons(Window window) =>
        [.. window.GetVisualDescendants().OfType<Button>().Where(b => b.Name == "HistoryUndoButton" && b.IsEffectivelyVisible)];

    internal static List<TintedMask> Doors(Window window) =>
        [.. window.GetVisualDescendants().OfType<TintedMask>().Where(m => m.Name == "HistoryDoor" && m.IsEffectivelyVisible)];

    internal static List<bool> Threads(Window window) =>
        [.. window.GetVisualDescendants().OfType<Border>().Where(b => b.Name == "HistoryThread").Select(b => b.IsVisible)];

    private static List<(bool IsVisible, Rect At)> ThreadsNamed(Window window, string name) =>
        [.. window.GetVisualDescendants().OfType<Border>().Where(b => b.Name == name).Select(b => (b.IsVisible, BoundsIn(window, b)))];

    internal static Rect BoundsIn(Window window, Control control) =>
        new(control.TranslatePoint(default, window)!.Value, control.Bounds.Size); // ! it's in the window: found among its descendants.

    internal static void Settle(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    /// <summary>Hair Pack turned on, then Red Boots, then the 4 GB patch, with History shown.</summary>
    internal static async Task<(MainWindow Window, MainWindowViewModel ViewModel)> OpenWithThreeChangesAsync(HomeScenario home)
    {
        var (window, viewModel) = await home.OpenAsync();
        await home.Mods.ImportAsync(viewModel, MockUnixSupport.Path(@"C:\Users\Me\Downloads\Red Boots.zip"), ("red_boots.dds", "DDS boots"));
        await home.Mods.ActivateAsync(viewModel, "Red Boots");
        await viewModel.Fixes.Change.ApplyLargeAddressAwareCommand.ExecuteAsync(null);
        await viewModel.Fixes.Change.ApplyCommand.ExecuteAsync(null);
        await viewModel.CheckingGame;
        viewModel.SelectedPage = MainWindowViewModel.HistoryPage;
        Settle(window);
        return (window, viewModel);
    }

    private Task<(MainWindow Window, MainWindowViewModel ViewModel)> OpenOnHistoryAsync() => OpenWithThreeChangesAsync(_home);
}
