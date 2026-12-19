using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Application.Abstractions;
using DAORework.Application.Looks;
using DAORework.Core.Looks;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>A look of your own is kept as each part of it changes, one save after another (M7, ADR-0017).</summary>
public sealed class OwnLookKeptTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public OwnLookKeptTests()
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
    public async Task TheNameAlone_IsKept()
    {
        var (window, settings) = await OpenOnLookAsync();
        await settings.Looks.MakeYourOwnCommand.ExecuteAsync(null);

        settings.Details.Name = "Autumn";
        await settings.Details.Saving;
        Settle(window);

        Assert.Equal("Autumn", (await KeptAsync()).Single().Name);
        Assert.Equal("Autumn", settings.Looks.Tiles[^1].Name);
    }

    [AvaloniaFact]
    public async Task AColourAlone_ChangesTheWindowAtOnce()
    {
        var (window, settings) = await OpenOnLookAsync();
        await settings.Looks.MakeYourOwnCommand.ExecuteAsync(null);
        var before = AccentShown();

        settings.Details.PickAccentCommand.Execute("#3BA3D9");
        await settings.Details.Saving;
        Settle(window);

        Assert.Equal("#3BA3D9", (await KeptAsync()).Single().Accent);
        Assert.NotEqual(before, AccentShown());
    }

    [AvaloniaFact]
    public async Task MakingTwo_GivesEachItsOwnName()
    {
        var (_, settings) = await OpenOnLookAsync();

        await settings.Looks.MakeYourOwnCommand.ExecuteAsync(null);
        await settings.Looks.MakeYourOwnCommand.ExecuteAsync(null);

        Assert.Equal(["My look", "My look 2"], settings.Looks.Tiles.Where(tile => tile.Own is not null).Select(tile => tile.Name));
        Assert.False(settings.Looks.IsError, settings.Looks.StatusMessage);
    }

    [AvaloniaFact]
    public async Task ReadingTheLooksAgain_ShowsTheLookOnAsItIsNow()
    {
        var (window, settings) = await OpenOnLookAsync();
        await settings.Looks.MakeYourOwnCommand.ExecuteAsync(null);
        var mine = settings.Looks.WornLook!; // Making one puts it on.

        await _host.Resolve<UpdateLook>().ExecuteAsync(new UpdateLookRequest(mine.Id, "Changed elsewhere", mine.BaseTheme, null), TestContext.Current.CancellationToken);
        await settings.LoadAsync(TestContext.Current.CancellationToken);
        Settle(window);

        Assert.Equal(mine.Id, settings.Looks.WornId);
        Assert.Equal("Changed elsewhere", settings.Details.Name);
    }

    [AvaloniaFact]
    public async Task ASaveStartedFirst_ThatEndsLast_DoesntUndoTheLaterChange()
    {
        var (window, settings) = await OpenOnLookAsync();
        await settings.Looks.MakeYourOwnCommand.ExecuteAsync(null);
        using var store = new HeldLookStore(_host.Resolve<ILookStore>());
        var details = new LookDetailsViewModel(new UpdateLook(store), _host.Resolve<LookPresenter>(), NullLogger<LookDetailsViewModel>.Instance);
        details.Edit(settings.Looks.WornLook);

        details.Name = "First"; // Its save waits, as on a slow disk, until the second change is made.
        await UntilAsync(window, () => store.Saves >= 1);
        details.Name = "Second";
        store.Release();
        await details.Saving;
        await UntilAsync(window, () => store.Done >= 2); // Both written, whichever order they ended in.

        Assert.Equal("Second", (await KeptAsync()).Single().Name);
    }

    [AvaloniaFact]
    public async Task OpeningALook_SavesNothing()
    {
        var (_, settings) = await OpenOnLookAsync();
        await settings.Looks.MakeYourOwnCommand.ExecuteAsync(null);
        using var store = new HeldLookStore(_host.Resolve<ILookStore>());
        store.Release();
        var details = new LookDetailsViewModel(new UpdateLook(store), _host.Resolve<LookPresenter>(), NullLogger<LookDetailsViewModel>.Instance);

        details.Edit(settings.Looks.WornLook);
        await details.Saving;

        Assert.Equal(0, store.Saves); // Filling in its fields isn't a change, so nothing is written with half of them.
    }

    [AvaloniaFact]
    public async Task MakingOne_WhileAProfileHasItsOwnLook_GivesThatProfileTheNewOne()
    {
        var (window, settings) = await OpenOnLookAsync();
        var own = ((MainWindowViewModel)window.DataContext!).Profile.Look; // The window is opened with it.
        await own.ChooseCommand.ExecuteAsync(own.Choices.Single(choice => choice.Id == AppThemes.TheFade.Id));

        await settings.Looks.MakeYourOwnCommand.ExecuteAsync(null);

        var mine = settings.Looks.Tiles[^1];
        Assert.False(settings.Looks.IsError, settings.Looks.StatusMessage);
        Assert.Equal(mine.Id, own.SelectedChoice?.Id);
        Assert.Equal(mine.Id, settings.Looks.WornId);
    }

    private static object? AccentShown() =>
        Avalonia.Application.Current!.TryGetResource(ThemeTokens.ColorKey("Accent"), Avalonia.Application.Current.ActualThemeVariant, out var accent) ? accent : null;

    private static void Settle(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private static async Task UntilAsync(Window window, Func<bool> done)
    {
        for (var i = 0; i < 250 && !done(); i++)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
            Settle(window);
        }

        Assert.True(done());
    }

    private async Task<IReadOnlyList<Look>> KeptAsync() =>
        (await _host.Resolve<ListLooks>().ExecuteAsync(new ListLooksRequest(), TestContext.Current.CancellationToken)).Value.Looks;

    private async Task<(MainWindow Window, SettingsPageViewModel Settings)> OpenOnLookAsync()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        ModsTabScenario.Show<LookPart>(window);
        return (window, viewModel.Settings);
    }

    // The first save waits until released; the rest go straight through.
    private sealed class HeldLookStore(ILookStore inner) : ILookStore, IDisposable
    {
        private readonly ManualResetEventSlim _gate = new();
        private int _saves;
        private int _done;

        public int Saves => Volatile.Read(ref _saves);

        public int Done => Volatile.Read(ref _done);

        public void Release() => _gate.Set();

        public void Dispose() => _gate.Dispose();

        public Task<LookListing> ListAsync(CancellationToken cancellationToken = default) => inner.ListAsync(cancellationToken);

        public Task<DAORework.Core.Common.Result<Look>> LoadAsync(string lookId, CancellationToken cancellationToken = default) => inner.LoadAsync(lookId, cancellationToken);

        public async Task SaveAsync(Look look, CancellationToken cancellationToken = default)
        {
            if (Interlocked.Increment(ref _saves) == 1)
            {
                await Task.Run(() => _gate.Wait(TimeSpan.FromSeconds(10), cancellationToken), cancellationToken);
            }

            await inner.SaveAsync(look, cancellationToken);
            Interlocked.Increment(ref _done);
        }

        public Task DeleteAsync(string lookId, CancellationToken cancellationToken = default) => inner.DeleteAsync(lookId, cancellationToken);
    }
}
