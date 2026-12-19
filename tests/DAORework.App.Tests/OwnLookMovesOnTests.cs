using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using DAORework.App.Tests.Fakes;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Application.Abstractions;
using DAORework.Application.Looks;
using DAORework.Core.Looks;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>
/// A look of your own while its saves are still running (M7, ADR-0017): a save keeps to its own look when the editor
/// moves on, a refused colour holds back nothing after it, and Enter keeps what was typed.
/// </summary>
public sealed class OwnLookMovesOnTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public OwnLookMovesOnTests()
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
    public async Task ASaveEndingAfterTheEditorMovesOn_WritesOnlyItsOwnLook()
    {
        var (window, settings) = await OpenOnLookAsync();
        await settings.Looks.MakeYourOwnCommand.ExecuteAsync(null);
        var first = settings.Looks.WornLook!; // Making one puts it on.
        await settings.Looks.MakeYourOwnCommand.ExecuteAsync(null);
        var second = settings.Looks.WornLook!;
        using var store = new HeldLookStore(_host.Resolve<ILookStore>());
        var details = Details(store);
        details.Edit(first);

        details.Name = "Held"; // Its save waits, as on a slow disk.
        await UntilAsync(window, () => store.Saves >= 1);
        details.Name = "Kept"; // This one waits behind it.
        details.Edit(second); // A tile, a profile or Make your own moves the editor on.
        store.Release();
        await details.Saving;
        await UntilAsync(window, () => store.Done >= 2);

        Assert.Equal(second.Id, details.Look?.Id);
        Assert.Equal(second.Name, details.Name);
        var kept = await KeptAsync();
        Assert.Equal("Kept", kept.Single(look => look.Id == first.Id).Name);
        Assert.Equal(second.Name, kept.Single(look => look.Id == second.Id).Name);
    }

    [AvaloniaFact]
    public async Task AColourSavedAfterAnotherLookIsOn_DoesntPutItsLookBack()
    {
        var (window, settings) = await OpenOnLookAsync();
        await settings.Looks.MakeYourOwnCommand.ExecuteAsync(null);
        var mine = settings.Looks.WornLook!; // Making one puts it on.
        using var store = new HeldLookStore(_host.Resolve<ILookStore>());
        var details = Details(store);
        details.Edit(mine);
        settings.Looks.WornChanged += (_, look) => details.Edit(look); // As the page's own editor follows the tiles.

        details.PickAccentCommand.Execute("#3BA3D9");
        await UntilAsync(window, () => store.Saves >= 1);
        await settings.Looks.PickCommand.ExecuteAsync(settings.Looks.Tiles.Single(tile => tile.Id == AppThemes.TheFade.Id));
        store.Release();
        await details.Saving;
        Settle(window);

        Assert.Same(AppThemes.TheFade, Switcher.Current);
        Assert.Null(Switcher.CurrentLookId);
        Assert.Equal(AppThemes.TheFade.Id, settings.Looks.WornId);
        Assert.Equal("#3BA3D9", (await KeptAsync()).Single().Accent); // The colour is still kept, on its own look.
    }

    [AvaloniaFact]
    public async Task ARefusedColour_DoesntHoldBackTheNextChange()
    {
        var (window, settings) = await OpenOnLookAsync();
        await settings.Looks.MakeYourOwnCommand.ExecuteAsync(null);
        var details = settings.Details;
        var before = details.Accent;

        details.Accent = "#D03030";
        await details.Saving;
        Assert.True(details.IsError);
        Assert.Equal(before, details.Accent); // Back to the colour that's kept.
        details.Name = "Autumn";
        await details.Saving;
        Settle(window);

        Assert.False(details.IsError, details.StatusMessage);
        Assert.Equal("Autumn", (await KeptAsync()).Single().Name);
    }

    [AvaloniaFact]
    public async Task ATypedColour_IsShownAsItsKept_SoItsSwatchIsRinged()
    {
        var (_, settings) = await OpenOnLookAsync();
        await settings.Looks.MakeYourOwnCommand.ExecuteAsync(null);

        settings.Details.Accent = "#3ba3d9";
        await settings.Details.Saving;

        Assert.Equal("#3BA3D9", settings.Details.Accent);
        Assert.Contains(settings.Details.Swatches, swatch => swatch.Hex == settings.Details.Accent);
    }

    [AvaloniaFact]
    public async Task Enter_KeepsTheNameAndTheColour_WithoutLeavingTheBox()
    {
        var (window, settings) = await OpenOnLookAsync();
        await settings.Looks.MakeYourOwnCommand.ExecuteAsync(null);
        Settle(window);

        Type(Shown<TextBox>(window, "LookName"), "Autumn");
        Type(Shown<TextBox>(window, "LookAccent"), "#4F8A6E");
        await settings.Details.Saving;

        var kept = (await KeptAsync()).Single();
        Assert.Equal(("Autumn", "#4F8A6E"), (kept.Name, kept.Accent));
    }

    private static void Type(TextBox box, string text)
    {
        box.Text = text;
        box.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter, Source = box });
    }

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

    private LookDetailsViewModel Details(ILookStore store) =>
        new(new UpdateLook(store), _host.Resolve<LookPresenter>(), NullLogger<LookDetailsViewModel>.Instance);

    private async Task<IReadOnlyList<Look>> KeptAsync() =>
        (await _host.Resolve<ListLooks>().ExecuteAsync(new ListLooksRequest(), TestContext.Current.CancellationToken)).Value.Looks;

    private async Task<(MainWindow Window, SettingsPageViewModel Settings)> OpenOnLookAsync()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        ModsTabScenario.Show<LookPart>(window);
        return (window, viewModel.Settings);
    }
}
