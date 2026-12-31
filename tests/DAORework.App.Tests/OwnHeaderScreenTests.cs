using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.Services;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using DAORework.Application.Abstractions;
using DAORework.Core.Diagnostics;
using DAORework.Core.Headers;
using DAORework.Core.Preferences;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SkiaSharp;
using Xunit;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>ADR-0065 in the real window: <i>Header</i> in Settings, and the player's own picture behind the header.</summary>
public sealed class OwnHeaderScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "DAORework.Tests", Guid.NewGuid().ToString("N"));

    public OwnHeaderScreenTests()
    {
        _scenario = new ModsTabScenario(_host);
        Directory.CreateDirectory(_folder);
    }

    private static ThemeSwitcher Switcher => ((App)Avalonia.Application.Current!).Themes; // The headless host runs App.

    public void Dispose()
    {
        Switcher.Apply(AppThemes.Default);
        _host.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    [AvaloniaFact]
    public async Task TryIt_PutsTheDragonBehindTheHeader_InEveryLookButKorcari()
    {
        var (window, header) = await OpenAsync();
        header.Picked = (int)HeaderChoice.Own;
        Assert.True(Shown<HeaderBackdrop>(window, "HeaderBackdrop").IsVisible); // The look's own, until there is a picture.

        await header.TryOursCommand.ExecuteAsync(null);
        window.UpdateLayout();

        var picture = Assert.IsType<HeaderPicture>(header.Drawn);
        Assert.Equal((1024, 64, 48), (picture.Width, picture.Height, picture.FrameTimes.Count));
        Assert.Equal([HeaderLayerPlace.Far, HeaderLayerPlace.Air, HeaderLayerPlace.Middle, HeaderLayerPlace.Ground], picture.Layers.Select(layer => layer.Place));
        Assert.False(header.IsTheLooks);
        window.Height = 1000;
        Shown<Card>(window, "HeaderSettings").BringIntoView();
        window.UpdateLayout();
        Screenshots.Save(window, "p2.11-15-card");
        window.Height = 640;
        foreach (var theme in AppThemes.All)
        {
            Switcher.Apply(theme);
            window.UpdateLayout();
            Screenshots.Save(window, $"p2.11-15-dragon-{theme.Id}");
            Assert.Equal(theme == AppThemes.Korcari, Own(window).Look is null);
        }

        header.PickedColours = (int)HeaderColours.Look;
        await header.Saving;
        Switcher.Apply(AppThemes.BloodAndShadow);
        window.UpdateLayout();
        Assert.True(Own(window).InLookColours);
        Screenshots.Save(window, "p2.11-15-dragon-look-colours");
    }

    [AvaloniaFact]
    public async Task ItIsRemembered_AndNothingIsPlain()
    {
        var (_, header) = await OpenAsync();
        await header.TryOursCommand.ExecuteAsync(null);
        header.PickedColours = (int)HeaderColours.Look;
        await header.Saving;

        var again = _host.Resolve<OwnHeaderViewModel>();
        await again.LoadAsync(TestContext.Current.CancellationToken);
        Assert.Equal(("sleeping-ridge.aseprite", (int)HeaderChoice.Own, true), (again.Name, again.Picked, again.InLookColours));
        Assert.NotNull(again.Drawn);

        again.Picked = (int)HeaderChoice.Nothing;
        await again.Saving;
        Assert.Equal((null, false), (again.Drawn, again.IsTheLooks));
        Assert.Equal(HeaderChoice.Nothing, (await _host.Resolve<IPreferencesStore>().LoadAsync(TestContext.Current.CancellationToken)).Value.Header);

        again.Picked = (int)HeaderChoice.Own;
        Assert.NotNull(again.Drawn); // The picture was kept meanwhile.
    }

    [AvaloniaFact]
    public async Task APickMadeWhileItLoads_Stands_AndLeavesTheSavedColours()
    {
        var store = _host.Resolve<IPreferencesStore>();
        await store.SaveAsync(new AppPreferences { Header = HeaderChoice.Nothing, HeaderColours = HeaderColours.Look }, TestContext.Current.CancellationToken);
        var header = _host.Resolve<OwnHeaderViewModel>();

        var loading = header.LoadAsync(TestContext.Current.CancellationToken);
        header.Picked = (int)HeaderChoice.Own;
        await loading;
        await header.Saving;

        var saved = (await store.LoadAsync(TestContext.Current.CancellationToken)).Value;
        Assert.Equal((HeaderChoice.Own, HeaderColours.Look), (saved.Header, saved.HeaderColours));
        Assert.Equal((int)HeaderColours.Look, header.PickedColours);
    }

    [AvaloniaFact]
    public async Task AFileItCantRead_ChosenWhileItLoads_LeavesTheSavedChoice()
    {
        await _host.Resolve<IPreferencesStore>().SaveAsync(new AppPreferences { Header = HeaderChoice.Nothing }, TestContext.Current.CancellationToken);
        var header = _host.Resolve<OwnHeaderViewModel>();

        var loading = header.LoadAsync(TestContext.Current.CancellationToken);
        await header.UseAsync("gone.png", TestContext.Current.CancellationToken);
        await loading;

        Assert.True(header.IsError);
        Assert.Equal((int)HeaderChoice.Nothing, header.Picked);
    }

    [AvaloniaFact]
    public async Task ADialogThatCantOpen_IsAnErrorOnTheCard()
    {
        using var host = new AppTestHost(services => services.Replace(ServiceDescriptor.Singleton<IPathPicker>(_ => new BrokenPicker())));
        var header = host.Resolve<OwnHeaderViewModel>();

        await header.ChooseCommand.ExecuteAsync(null);

        Assert.True(header.IsError);
    }

    [AvaloniaFact]
    public async Task AFileItCantRead_ChangesNothing_AndSaysWhy()
    {
        var (window, header) = await OpenAsync();
        await header.TryOursCommand.ExecuteAsync(null);
        var before = header.Drawn;
        var broken = Path.Combine(_folder, "broken.png");
        await File.WriteAllTextAsync(broken, "Not a picture.", TestContext.Current.CancellationToken);
        _host.Picker.Enqueue(broken);

        await header.ChooseCommand.ExecuteAsync(null);
        window.UpdateLayout();

        Assert.True(header.IsError);
        Assert.Contains(DiagnosticCodes.HeaderPictureUnreadable, header.StatusMessage, StringComparison.Ordinal);
        Assert.Same(before, header.Drawn);
        Screenshots.Save(window, "p2.11-15-refused");
    }

    [AvaloniaFact]
    public async Task SaveIt_WritesTheStarter_WhichCanBeChosenBack()
    {
        var (_, header) = await OpenAsync();
        var path = Path.Combine(_folder, "mine.aseprite");
        _host.Picker.Enqueue(path);
        await header.SaveOursCommand.ExecuteAsync(null);
        Assert.False(header.IsError);

        _host.Picker.Enqueue(path);
        await header.ChooseCommand.ExecuteAsync(null);
        Assert.Equal("mine.aseprite", header.Name);
        Assert.Equal(48, header.Drawn!.FrameTimes.Count);

        _host.Picker.Enqueue(null); // Cancelled.
        await header.ChooseCommand.ExecuteAsync(null);
        Assert.Equal("mine.aseprite", header.Name);
    }

    [AvaloniaFact]
    public async Task TheFade_FollowsTheWords_AsAStatusLineComesAndGoes()
    {
        var (window, header) = await OpenAsync();
        await header.TryOursCommand.ExecuteAsync(null);
        window.UpdateLayout();
        var own = Own(window);
        var label = own.WordsEnd;
        Assert.InRange(label, 60, 200);

        var launch = ((MainWindowViewModel)window.DataContext!).Launch;
        (launch.StatusMessage, launch.IsError) = ("The game didn't start, and this line is long enough to go well past the profile's name.", true);
        window.UpdateLayout();
        Assert.True(own.WordsEnd > label + 200);
        Assert.True(own.IsUnderError);
        Screenshots.Save(window, "p2.11-15-error");

        launch.StatusMessage = string.Empty;
        window.UpdateLayout();
        Assert.Equal(label, own.WordsEnd);
    }

    [AvaloniaFact]
    public async Task AtRealScale_ItFillsAWideWindow_AtEachScaling()
    {
        using var host = new AppTestHost();
        var (window, viewModel) = await new RealScaleScenario(host).OpenAsync();
        await viewModel.Settings.Header.TryOursCommand.ExecuteAsync(null);
        window.Width = 1400;
        foreach (var scaling in new[] { 1, 1.5, 2 })
        {
            window.SetRenderScaling(scaling);
            window.UpdateLayout();
            using var picture = SKBitmap.Decode(Screenshots.Save(window, $"real-scale-own-header-{scaling * 100}"));

            // The ground repeats past the painting's own 1024, out to both edges.
            var (row, sky) = ((int)(95 * scaling), picture.GetPixel(picture.Width / 2, 5));
            Assert.All([5, picture.Width - 5], x => Assert.NotEqual(sky, picture.GetPixel(x, row)));
        }
    }

    private static OwnHeaderBackdrop Own(Window window) => window.GetVisualDescendants().OfType<OwnHeaderBackdrop>().Single();

    private async Task<(Window Window, OwnHeaderViewModel Header)> OpenAsync()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        viewModel.SelectedPage = MainWindowViewModel.SettingsPage;
        viewModel.Settings.Part = SettingsPart.Look;
        window.UpdateLayout();
        return (window, viewModel.Settings.Header);
    }

    private sealed class BrokenPicker : IPathPicker
    {
        public Task<string?> PickFolderAsync(string title, CancellationToken cancellationToken = default) => throw new InvalidOperationException();

        public Task<string?> PickFileAsync(string title, string filterName, IReadOnlyList<string> patterns, CancellationToken cancellationToken = default) => throw new InvalidOperationException();

        public Task<string?> PickSaveFileAsync(string title, string suggestedName, string filterName, IReadOnlyList<string> patterns, CancellationToken cancellationToken = default) => throw new InvalidOperationException();

        public Task<IReadOnlyList<string>> PickFilesAsync(string title, string filterName, IReadOnlyList<string> patterns, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
    }
}
