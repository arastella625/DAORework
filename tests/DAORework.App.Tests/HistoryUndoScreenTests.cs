using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using DAORework.Core.Common;
using Xunit;
using static DAORework.App.Tests.HistoryScreenTests;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>
/// Undoing in History (M6, P2.11-11): pointing at <i>Undo to here</i> lights every change that goes with it, the sheet
/// names them, and their bars lift off one after another before it's undone. Undoing a mod leaves a fix alone.
/// </summary>
public sealed class HistoryUndoScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly HomeScenario _home;

    public HistoryUndoScreenTests()
    {
        _home = new HomeScenario(_host);
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task PointingAtUndoToHere_LightsTheChangesThatGoWithIt_AndNotTheFix()
    {
        var (window, _) = await OpenWithThreeChangesAsync(_home);
        var oldest = UndoButtons(window)[2];

        window.MouseMove(Centre(window, oldest), RawInputModifiers.None);
        Settle(window);

        Assert.Equal([false, true, true], LitBands(window));
        Screenshots.Save(window, "history-lit");

        window.MouseMove(new Point(4, 4), RawInputModifiers.None);
        Settle(window);
        Assert.Equal([false, false, false], LitBands(window));

        UndoButtons(window)[1].Focus(); // From the keyboard too: the newest mod's Undo is its own alone.
        Settle(window);
        Assert.Equal([false, true, false], LitBands(window));
    }

    [AvaloniaFact]
    public async Task OnceAsked_NothingStaysLit_AsTheSheetNamesThem()
    {
        var (_, viewModel) = await OpenWithThreeChangesAsync(_home);
        var history = viewModel.Home.History;
        var oldest = history.Days[0].Rows[2];
        history.Light(oldest); // Pointed at with the mouse, which stays where it was as the sheet opens.

        await history.UndoCommand.ExecuteAsync(oldest);

        Assert.NotNull(viewModel.ModsTab.Changes.Question);
        Assert.All(history.Days[0].Rows, row => Assert.False(row.IsLit));
    }

    [AvaloniaFact]
    public async Task UndoToHere_NamesEachChange_ThenUndoesThemAll_AndLeavesTheFix()
    {
        var (window, viewModel) = await OpenWithThreeChangesAsync(_home);
        var mods = viewModel.ModsTab.Changes;

        await PressAsync(window, UndoButtons(window)[2], () => mods.Question is not null);

        Assert.Equal("Undo 2 changes", mods.Question!.Title);
        Assert.Equal(
            "Undoes “Turned on Red Boots”.\nUndoes “Turned on Hair Pack”.\nYour fixes and saves don't change.",
            Shown<TextBlock>(window, "QuestionText").Text);
        Screenshots.Save(window, "history-undo-sheet");

        await PressAsync(window, "ConfirmQuestionButton", () => viewModel.Home.History.Message is not null && !mods.IsBusy);
        await viewModel.CheckingGame;
        Settle(window);

        Assert.Equal("Undid 2 changes.", Shown<TextBlock>(window, "HistoryStatus").Text);
        Assert.Empty(_home.Mods.DeployedHair());
        Assert.DoesNotContain(_host.FileSystem.AllFiles, f => f.EndsWith("red_boots.dds", StringComparison.Ordinal) && f.Contains("override", StringComparison.OrdinalIgnoreCase));
        Assert.True(FixFixtures.LargeAddressAware(_host.FileSystem.File.ReadAllBytes(GamePaths.GameExecutable(AppTestHost.InstallDirectory))));
        Assert.Equal(["Turned on 4 GB patch"], viewModel.Home.History.Days.SelectMany(d => d.Rows).Select(r => r.Text));
        Assert.Equal("Undone: 2 changes", viewModel.Home.Last.Text);
        Screenshots.Save(window, "history-undone");
    }

    [AvaloniaFact]
    public async Task TheBars_LiftOneAfterAnother_NewestFirst_BeforeAnythingIsUndone()
    {
        _host.Animations.AreOn = true;
        var (window, viewModel) = await OpenWithThreeChangesAsync(_home);
        var history = viewModel.Home.History;
        (history.LiftGap, history.LiftTime) = (TimeSpan.FromMilliseconds(120), TimeSpan.FromMilliseconds(400));
        var lifted = new List<string>();
        var when = new List<TimeSpan>();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        foreach (var row in history.Days.SelectMany(d => d.Rows))
        {
            row.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(HistoryRow.IsLifting) && row.IsLifting)
                {
                    when.Add(clock.Elapsed);
                    Settle(window);
                    var door = Doors(window)[history.Days[0].Rows.ToList().IndexOf(row)];
                    lifted.Add($"{row.Text} | {door.Mark} | {door.Player.Strip is not null} | {_home.Mods.DeployedHair().Count} | {viewModel.Change.Title}");
                    if (lifted.Count == 2)
                    {
                        Doors(window).ForEach(each => Enumerable.Range(0, 8).ToList().ForEach(_ => each.Player.Step())); // Part way up.
                        Settle(window);
                        Screenshots.Save(window, "history-lifting");
                    }
                }
            };
        }

        await PressAsync(window, UndoButtons(window)[2], () => viewModel.ModsTab.Changes.Question is not null);
        await viewModel.ModsTab.Changes.Question!.Confirm.ExecuteAsync(null);

        Assert.Equal(
            ["Turned on Red Boots | mark-shield-applying-doors-shut | True | 1 | Undoing 2 changes", "Turned on Hair Pack | mark-shield-applying-doors-shut | True | 1 | Undoing 2 changes"],
            lifted);
        Assert.True(when[1] - when[0] >= TimeSpan.FromMilliseconds(100), $"The second bar lifted {(when[1] - when[0]).TotalMilliseconds} ms after the first.");
        Assert.True(clock.Elapsed - when[1] >= TimeSpan.FromMilliseconds(250), "It was undone before the last bar was up.");
        Assert.Empty(_home.Mods.DeployedHair());
        await viewModel.CheckingGame;
    }

    [AvaloniaTheory]
    [InlineData(false, "witch-of-the-wilds")]
    [InlineData(true, "korcari")] // A plain look has no clips to play.
    public async Task WithMotionOff_OrInAPlainLook_ItsUndoneAtOnce_WithNoBarLifted(bool motion, string look)
    {
        _host.Animations.AreOn = motion;
        var (window, viewModel) = await OpenWithThreeChangesAsync(_home);
        var themes = ((App)Avalonia.Application.Current!).Themes;
        try
        {
            themes.Apply(AppThemes.All.Single(t => t.Id == look));
            Settle(window);
            var history = viewModel.Home.History;
            (history.LiftGap, history.LiftTime) = (TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30)); // A test that waited would time out.
            var rows = history.Days.SelectMany(d => d.Rows).ToList();

            await PressAsync(window, UndoButtons(window)[1], () => viewModel.ModsTab.Changes.Question is not null);
            await viewModel.ModsTab.Changes.Question!.Confirm.ExecuteAsync(null);

            Assert.All(rows, row => Assert.False(row.IsLifting));
            Assert.Equal("Undone: Turned on Red Boots.", history.Message);
            Assert.Single(_home.Mods.DeployedHair());
            await viewModel.CheckingGame;
        }
        finally
        {
            themes.Apply(AppThemes.Default);
        }
    }

    [AvaloniaFact]
    public async Task UndoToHere_OnAFix_TakesTheFixesSince_AndLeavesTheMods()
    {
        var (window, viewModel) = await _home.OpenAsync();
        var fixes = viewModel.Fixes;
        await fixes.Change.ApplyLargeAddressAwareCommand.ExecuteAsync(null);
        await fixes.Change.ApplyCommand.ExecuteAsync(null);
        await fixes.Change.RemoveLargeAddressAwareCommand.ExecuteAsync(null);
        await fixes.Change.ApplyCommand.ExecuteAsync(null);
        await viewModel.CheckingGame;
        viewModel.SelectedPage = MainWindowViewModel.HistoryPage;
        Settle(window);
        Assert.Equal(["Turned off 4 GB patch", "Turned on 4 GB patch", "Turned on Hair Pack"], viewModel.Home.History.Days[0].Rows.Select(r => r.Text));

        await PressAsync(window, UndoButtons(window)[1], () => fixes.Status.Question is not null);

        Assert.Equal("Undoes \u201cTurned off 4 GB patch\u201d.\nUndoes \u201cTurned on 4 GB patch\u201d.\nYour mods and saves don't change.", fixes.Status.Question!.Text);
        await PressAsync(window, "ConfirmQuestionButton", () => viewModel.Home.History.Message is not null && !fixes.Status.IsBusy);
        await viewModel.CheckingGame;
        Assert.Equal(["Turned on Hair Pack"], viewModel.Home.History.Days[0].Rows.Select(r => r.Text));
        Assert.Single(_home.Mods.DeployedHair());
    }

    [AvaloniaFact]
    public async Task UndoingTheFix_LeavesTheMods_AndShowGoesAway_WithOneKindLeft()
    {
        var (window, viewModel) = await OpenWithThreeChangesAsync(_home);
        var fixes = viewModel.Fixes.Status;
        Shown<ComboBox>(window, "HistoryShowBox").SelectedIndex = 2; // Fixes alone.
        Settle(window);

        await PressAsync(window, UndoButtons(window)[0], () => fixes.Question is not null);
        Assert.Equal("Undo", fixes.Question!.Title);
        await PressAsync(window, "ConfirmQuestionButton", () => viewModel.Home.History.Message is not null && !fixes.IsBusy);
        await viewModel.CheckingGame;

        Assert.Equal("Undone: Turned on 4 GB patch.", viewModel.Home.History.Message);
        Settle(window);
        Assert.Equal(["Turned on Red Boots", "Turned on Hair Pack"], viewModel.Home.History.Days.SelectMany(d => d.Rows).Select(r => r.Text));
        Assert.Same(viewModel.Home.History.ShowChoices[0], viewModel.Home.History.Show); // No fix is left to keep to.
        Assert.False(Find<ComboBox>(window, "HistoryShowBox").IsEffectivelyVisible);
        Assert.Equal(["Just now", "Just now"], Unders(window));
        Assert.Single(_home.Mods.DeployedHair());
    }

    [AvaloniaFact]
    public async Task AnUndoThatFails_SaysSoInHistory()
    {
        var (window, viewModel) = await _home.OpenAsync();
        await viewModel.ModsTab.Activation.DeactivateCommand.ExecuteAsync(viewModel.Library.Mods.Single());
        await viewModel.ModsTab.Activation.ApplyCommand.ExecuteAsync(null);
        await viewModel.CheckingGame;
        viewModel.SelectedPage = MainWindowViewModel.HistoryPage;
        Settle(window);
        await PressAsync(window, UndoButtons(window)[0], () => viewModel.ModsTab.Changes.Question is not null);
        foreach (var copy in _host.FileSystem.AllFiles.Where(file => file.EndsWith("hair_pack.dds", StringComparison.Ordinal)).ToList())
        {
            _host.FileSystem.File.Delete(copy); // As when it was taken out of the Library meanwhile.
        }

        await viewModel.ModsTab.Changes.Question!.Confirm.ExecuteAsync(null);
        await viewModel.CheckingGame;
        Settle(window);

        Assert.StartsWith("Couldn't undo it", Shown<TextBlock>(window, "HistoryStatus").Text, StringComparison.Ordinal);
        Assert.Contains("Error", Find<TextBlock>(window, "HistoryStatus").Classes);
        Screenshots.Save(window, "history-undo-failed");

        await PressAsync(window, UndoButtons(window)[0], () => viewModel.ModsTab.Changes.Question is not null);
        Assert.Null(viewModel.Home.History.Message); // Asked again: what was said is about the last try.
    }

    [AvaloniaTheory]
    [InlineData("FinishButton", "Finish it")]
    [InlineData("RollBackInterruptedButton", "Put it back")]
    public async Task AFixThatStopped_IsAskedAboutInHistoryToo(string button, string words)
    {
        var (window, viewModel) = await _home.OpenAsync();
        viewModel.Fixes.Status.ChangeUnfinished = true;
        viewModel.SelectedPage = MainWindowViewModel.HistoryPage;

        await PressAsync(window, button, () => viewModel.Fixes.Status.Question is not null);

        Assert.Equal(words, Shown<Button>(window, "ConfirmQuestionButton").Content);
        Assert.Null(viewModel.ModsTab.Changes.Question);
        viewModel.Fixes.Status.ChangeUnfinished = false;
        Assert.Null(viewModel.Home.History.Stopped);
    }

    private static Point Centre(Window window, Control control) =>
        control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;

    private static List<bool> LitBands(Window window) =>
        [.. window.GetVisualDescendants().OfType<Border>().Where(b => b.Name == "LitBand").Select(b => b.IsVisible)];
}
