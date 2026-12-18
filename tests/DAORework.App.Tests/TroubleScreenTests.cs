using System.IO.Abstractions.TestingHelpers;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Mods.Planning;
using Xunit;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary><i>When something goes wrong</i> on Fixes (ADR-0066 §3, M4): the search and what's new since the last game.</summary>
public sealed class TroubleScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _small;

    public TroubleScreenTests()
    {
        _small = new ModsTabScenario(_host);
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task Fixes_HoldsBothCards_AndFindIt_AsksOnASheet_ThenTheFirstRoundsPreview()
    {
        var (window, viewModel) = await OpenOnFixesAsync();
        Assert.True(Shown<Control>(window, "FindProblemCard").IsEffectivelyVisible);
        Assert.True(Shown<Control>(window, "LastGameNothing").IsEffectivelyVisible);
        Assert.False(Find<Button>(window, "GoBackButton").IsEffectivelyVisible); // Nothing to go back to yet.
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<Button>(), b => b.Name == "FindProblemModButton"); // Gone from Mods.
        Screenshots.Save(window, "fixes-trouble");

        Shown<Button>(window, "FindProblemButton").Command!.Execute(null);
        Settle(window);
        Assert.True(Shown<Control>(window, "ProblemStartCard").IsEffectivelyVisible);
        Shown<TextBox>(window, "ProblemWords").Text = "the game crashes in Denerim";
        Shown<CheckBox>(window, "PlainFirstBox").IsChecked = true;
        Screenshots.Save(window, "fixes-find-start");

        Assert.Same(viewModel.Fixes.Trouble!.StartCommand, Shown<Button>(window, "StartSearchButton").Command);
        await viewModel.Fixes.Trouble.StartCommand.ExecuteAsync(null);
        Settle(window);

        var trouble = viewModel.Fixes.Trouble!;
        Assert.False(trouble.IsAsking);
        Assert.Equal("Turn off every mod", trouble.Search.Preview.Title);
        Assert.False(trouble.Search.IsTesting); // Nothing moves until Apply.
    }

    [AvaloniaFact]
    public async Task CancelOrEscape_OnTheSheet_StartsNothing()
    {
        var (window, viewModel) = await OpenOnFixesAsync();
        var trouble = viewModel.Fixes.Trouble!;
        trouble.AskCommand.Execute(null);
        Settle(window);

        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        window.KeyReleaseQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Settle(window);
        Assert.False(trouble.IsAsking);

        trouble.AskCommand.Execute(null);
        trouble.CancelAskCommand.Execute(null);

        Assert.False(trouble.IsAsking);
        Assert.True(trouble.Search.IsIdle);
        Assert.Null(trouble.Search.Preview.Title);
    }

    [AvaloniaFact]
    public async Task ARound_TakesTheFixesPlace_AndShowsEveryModItTests()
    {
        var (window, viewModel) = await OpenOnFixesAsync();
        var trouble = viewModel.Fixes.Trouble!;
        await StartAsync(trouble);
        Settle(window);

        Assert.True(Shown<Control>(window, "ProblemSearchCard").IsEffectivelyVisible);
        Assert.False(Find<Control>(window, "LargeAddressAwareCard").IsEffectivelyVisible);
        Assert.False(Find<Control>(window, "FindProblemCard").IsEffectivelyVisible);
        Assert.Equal([SuspectState.On, SuspectState.On, SuspectState.Off, SuspectState.Off], trouble.Suspects.Select(s => s.State));
        Assert.Equal([1, 1, 0.35, 0.35], Shown<ItemsControl>(window, "Suspects").GetVisualDescendants().OfType<ModThumb>().Select(t => t.Opacity)); // Lit, then dark.
        Assert.Equal("Pretty, still on", trouble.Suspects[0].Says);
        Assert.Equal("The problem is in the 2 still on", trouble.StillMeans);
        Assert.False(Find<Button>(window, "ForgetSearchButton").IsEffectivelyVisible); // Only when going back can't be planned.
        trouble.AskCommand.Execute(null); // As Home's step does: the search under way is what Fixes shows.
        Assert.False(trouble.IsAsking);
        Screenshots.Save(window, "fixes-find-round");

        await trouble.Search.StillHappensCommand.ExecuteAsync(null);
        await trouble.Search.ApplyCommand.ExecuteAsync(null);

        Assert.Equal([SuspectState.On, SuspectState.Off, SuspectState.Cleared, SuspectState.Cleared], trouble.Suspects.Select(s => s.State));
        Assert.Equal("1 still on, 1 off this round, 2 ruled out", string.Join(", ", trouble.StillOn, trouble.OffNow, trouble.RuledOut));
        Settle(window);
        Screenshots.Save(window, "fixes-find-round-2");
    }

    [AvaloniaFact]
    public async Task LooksLeftOn_AreNeitherTestedNorRuledOut()
    {
        var (_, viewModel) = await OpenOnFixesAsync();
        var trouble = viewModel.Fixes.Trouble!;
        trouble.Search.KeepLooksOn = true;

        await StartAsync(trouble);

        Assert.Equal(3, trouble.Suspects.Count);
        Assert.DoesNotContain(trouble.Suspects, s => s.Mod.Title == "Pretty");
        Assert.Equal("0 ruled out", trouble.RuledOut);
    }

    [AvaloniaFact]
    public async Task Found_ShowsTheModsPicture_ThenEverythingGoesBackWithoutIt()
    {
        var (window, viewModel) = await OpenOnFixesAsync();
        var trouble = viewModel.Fixes.Trouble!;
        await StartAsync(trouble);
        while (trouble.Search.IsTesting)
        {
            var culpritOn = viewModel.ModsTab.Activation.ActiveModIds.Contains(trouble.Suspects.First(s => s.Mod.Title == "Talk").Mod.Id);
            await (culpritOn ? trouble.Search.StillHappensCommand : trouble.Search.ItsGoneCommand).ExecuteAsync(null);
            if (trouble.Search.CanApply)
            {
                await trouble.Search.ApplyCommand.ExecuteAsync(null);
            }
        }

        Settle(window);
        Assert.Equal("Talk", trouble.Culprit?.Title);
        Assert.True(Shown<Control>(window, "CulpritPicture").IsEffectivelyVisible);
        Screenshots.Save(window, "fixes-find-found");

        Assert.Same(trouble.Search.PutBackWithoutCommand, Shown<Button>(window, "PutBackWithoutButton").Command);
        await trouble.Search.PutBackWithoutCommand.ExecuteAsync(null);
        await trouble.Search.ApplyCommand.ExecuteAsync(null);
        Settle(window);

        Assert.True(trouble.Search.IsIdle);
        Assert.Empty(trouble.Suspects);
        Assert.True(Shown<Control>(window, "LargeAddressAwareCard").IsEffectivelyVisible);
        Assert.StartsWith("Everything is back, without Talk.", Shown<TextBlock>(window, "FindProblemStatus").Text, StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public async Task SinceTheLastGame_SaysWhatsNew_OnFixes_WithAWayBack()
    {
        var (window, viewModel) = await OpenOnFixesAsync();
        await viewModel.Launch.LaunchCommand.ExecuteAsync(null);
        var downloads = MockUnixSupport.Path(@"C:\Users\Me\Downloads");
        await _small.ImportAsync(viewModel, Path.Combine(downloads, "Later.zip"), ("later.gda", "Later"));
        var later = viewModel.Library.Mods.Single(m => m.Title == "Later");
        await viewModel.ModsTab.Activation.PlanChangeAsync(ModChangeKind.Activate, [later], TestContext.Current.CancellationToken);
        await viewModel.ModsTab.Activation.ApplyCommand.ExecuteAsync(null);
        viewModel.SelectedPage = MainWindowViewModel.FixesPage;
        Settle(window);

        Assert.EndsWith("this is what's new since then.", Shown<TextBlock>(window, "LastGameHeadline").Text, StringComparison.Ordinal);
        Assert.False(Find<TextBlock>(window, "LastGameNothing").IsEffectivelyVisible);
        Assert.True(Shown<Button>(window, "GoBackButton").IsEffectivelyVisible);
        Screenshots.Save(window, "fixes-since-last-game");
    }

    [AvaloniaFact]
    public async Task InEveryLook_ARoundReads()
    {
        var (window, viewModel) = await OpenOnFixesAsync();
        await viewModel.Fixes.Trouble!.Search.StillHappensCommand.ExecuteAsync(null); // Nothing under way: nothing happens.
        await StartAsync(viewModel.Fixes.Trouble);
        var themes = ((App)Avalonia.Application.Current!).Themes; // The headless host runs App.
        try
        {
            foreach (var look in AppThemes.All)
            {
                themes.Apply(look);
                Settle(window);
                Assert.True(Shown<Control>(window, "SuspectKey").IsEffectivelyVisible, look.Id);
                Screenshots.Save(window, $"fixes-find-round-{look.Id}");
            }
        }
        finally
        {
            themes.Apply(AppThemes.Default);
        }
    }

    [AvaloniaFact]
    public async Task AtTheSmallestWindow_TheStartSheetFits()
    {
        var (window, viewModel) = await OpenOnFixesAsync();
        (window.Width, window.Height) = (720, 480); // The window's least size.
        viewModel.Fixes.Trouble!.AskCommand.Execute(null);
        Settle(window);

        var card = Shown<Control>(window, "ProblemStartCard");
        Assert.True(new Rect(window.ClientSize).Contains(new Rect(card.TranslatePoint(default, window)!.Value, card.Bounds.Size)));
        Screenshots.Save(window, "fixes-find-start-smallest-window");
    }

    private static async Task StartAsync(TroubleViewModel trouble)
    {
        await trouble.StartCommand.ExecuteAsync(null);
        await trouble.Search.ApplyCommand.ExecuteAsync(null);
    }

    private static void Settle(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private async Task<(MainWindow Window, MainWindowViewModel ViewModel)> OpenOnFixesAsync()
    {
        var opened = await _small.OpenAsync();
        var downloads = MockUnixSupport.Path(@"C:\Users\Me\Downloads");
        foreach (var (name, file) in new[] { ("Pretty", "pretty.dds"), ("Rules", "rules.gda"), ("Talk", "talk.ncs"), ("Skills", "skills.gda") })
        {
            await _small.ImportAsync(opened.ViewModel, Path.Combine(downloads, name + ".zip"), (file, name));
        }

        var activation = opened.ViewModel.ModsTab.Activation;
        await activation.PlanChangeAsync(ModChangeKind.Activate, [.. opened.ViewModel.Library.Mods], TestContext.Current.CancellationToken);
        await activation.ApplyCommand.ExecuteAsync(null);
        opened.ViewModel.SelectedPage = MainWindowViewModel.FixesPage;
        Settle(opened.Window);
        return opened;
    }
}
