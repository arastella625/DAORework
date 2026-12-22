using System.IO.Abstractions.TestingHelpers;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Common;
using DAORework.Core.Mods.Combining;
using Xunit;
using static DAORework.App.Tests.ArrangeScenario;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>
/// <i>See what it adds</i> (P2.11-16, ADR-0069): on <i>About this mod</i>, beside its pictures, and under a preview's
/// options, every hairstyle, face and colour a mod adds, by name and who it's for. The XML is made up here.
/// </summary>
public sealed class WhatItAddsScreenTests : IDisposable
{
    internal const string Game = """
        <morph_config>
          <hairs><human_female><resource name="hf_har_base" cut="0" /></human_female><elf_female><resource name="ef_har_base" cut="0" /></elf_female></hairs>
          <heads><human_female><resource name="hf_hed_base" /></human_female></heads>
          <hair_colors><resource name="t3_har_base" /></hair_colors>
        </morph_config>
        """;

    internal const string Braids = """
        <morph_config>
          <hairs>
            <human_female><resource name="hf_har_base" cut="0" /><resource name="hf_har_braid_long" cut="0" /><resource name="hf_har_braid_crown" cut="0" /></human_female>
            <elf_female><resource name="ef_har_base" cut="0" /><resource name="hf_har_braid_long" cut="0" /></elf_female>
          </hairs>
          <heads><human_female><resource name="hf_hed_base" /><resource name="hf_hed_freckled" /></human_female></heads>
          <hair_colors><resource name="t3_har_base" /><resource name="har_copper" /><resource name="har_ash" /></hair_colors>
        </morph_config>
        """;

    internal static readonly string Downloads = MockUnixSupport.Path(@"C:\Users\Me\Downloads");
    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public WhatItAddsScreenTests()
    {
        _scenario = new ModsTabScenario(_host);
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task AboutThisMod_NamesEachHairstyleFaceAndColour_AndWhoItsFor()
    {
        var (window, viewModel) = await OpenWithBraidsAsync();

        Assert.Equal("Adds 3 hairstyles, 2 colours and more", Shown<TextBlock>(window, "AboutAdds").Text);
        var kinds = Kinds(window);
        Assert.Equal(["3 hairstyles", "1 face", "2 colours"], kinds.Select(k => k.Header));
        Assert.All(kinds, k => Assert.False(k.IsExpanded)); // Folded, so a mod with hundreds takes a line each.
        Open(window, kinds);

        Assert.Equal(["Human and elf, female", "Human, female", "Human, female", "Hair"], Texts(window, "AddedFor"));
        Assert.Equal(["Braid long", "Braid crown", "Freckled", "Copper, Ash"], Texts(window, "AddedNames")); // Tidied (ADR-0069 §2).
        Assert.Empty(Shown(window, "AddedNamesAsWritten"));
        Assert.Same(viewModel.Library.About.Mod!.Added, Shown<AddedNamesList>(window, "AboutAddedNames").DataContext);
        Screenshots.Save(window, "what-it-adds");
    }

    [AvaloniaFact]
    public async Task ItSitsBesideTheDownloadsPictures_BeforeTheModsOwnWords()
    {
        var (window, _) = await OpenWithBraidsAsync();

        var sheet = Shown<StackPanel>(window, "WhatItAdds");
        var order = sheet.GetVisualParent()!.GetVisualChildren().ToList();
        Assert.Equal(order.IndexOf(Named<Control>(window, "AddPictureButton").GetVisualParent()!) + 1, order.IndexOf(sheet));
    }

    [AvaloniaFact]
    public async Task AModThatCantBeCounted_SaysOnlyThatItAdds_AndNamesNothing()
    {
        // One mod and no game copy: nothing to count against, so nothing to name either (ADR-0069 §1).
        var (window, viewModel) = await _scenario.OpenAsync();
        await _scenario.ImportAsync(viewModel, Path.Combine(Downloads, "Braids.zip"), (GamePaths.ChargenMorphFileName, Braids));
        OpenSheet(window, viewModel, "Braids");

        Assert.Equal("Adds to character creation", Shown<TextBlock>(window, "AboutAdds").Text);
        Assert.Empty(Kinds(window));
    }

    [AvaloniaFact]
    public async Task AModThatAddsNothing_HasNoListAtAll()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await _scenario.ImportHairPackAsync(viewModel);
        OpenSheet(window, viewModel, "Hair Pack");

        Assert.False(Named<Control>(window, "WhatItAdds").IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public async Task TurningOnAModWithOptions_ShowsTheSameList_UnderItsChoices()
    {
        var (window, viewModel) = await OpenWithBraidsAsync(("Length/Short/braid.mmh", "short"), ("Length/Long/braid.mmh", "long"));
        var activation = viewModel.ModsTab.Activation;
        var braids = viewModel.Library.Mods.Single(m => m.Title == "Braids");
        viewModel.ModsTab.Library.About.CloseCommand.Execute(null);

        await activation.ActivateCommand.ExecuteAsync(braids);
        Settle(window);

        Assert.Single(activation.Options.Choices);
        var added = Assert.Single(activation.Options.Adds.Mods);
        Assert.Equal("What Braids adds", added.Title);
        Assert.Equal(Said(braids.Added), Said(added.Kinds)); // The same list as the mod's sheet.
        Assert.Equal(["3 hairstyles", "1 face", "2 colours"], Kinds(window).Select(k => k.Header));
        Screenshots.Save(window, "what-it-adds-options");

        activation.Options.Choices[0].Pick = activation.Options.Choices[0].Options[0];
        await activation.RepickCommand.ExecutionTask!;
        Assert.Same(added, Assert.Single(activation.Options.Adds.Mods)); // A pick changes nothing in it.

        activation.CancelPlanCommand.Execute(null);
        Assert.Empty(activation.Options.Adds.Mods);
    }

    [AvaloniaFact]
    public async Task InEveryLook_TheListReads()
    {
        var (window, _) = await OpenWithBraidsAsync();
        Open(window, Kinds(window));
        var themes = ((App)Avalonia.Application.Current!).Themes; // The headless host runs App.
        try
        {
            foreach (var look in AppThemes.All)
            {
                themes.Apply(look);
                Settle(window);
                Assert.True(Shown<StackPanel>(window, "WhatItAdds").IsEffectivelyVisible, look.Id);
                Screenshots.Save(window, $"what-it-adds-{look.Id}");
            }
        }
        finally
        {
            themes.Apply(AppThemes.Default);
        }
    }

    [AvaloniaFact]
    public async Task AtTheSmallestWindow_TheNamesWrapInsideTheSheet()
    {
        var (window, _) = await OpenWithBraidsAsync();
        (window.Width, window.Height) = (720, 480); // The window's least size.
        Open(window, Kinds(window));

        var sheet = Shown<Control>(window, "AboutSheet");
        var edge = sheet.TranslatePoint(new Point(sheet.Bounds.Width, 0), window)!.Value.X;
        Assert.All(Shown(window, "AddedNames"), names => Assert.True(names.TranslatePoint(new Point(names.Bounds.Width, 0), window)!.Value.X <= edge));
        Shown<ScrollViewer>(window, "AboutScroller").Offset = new Vector(0, Shown<StackPanel>(window, "WhatItAdds").TranslatePoint(default, Shown<Control>(window, "AboutScroller"))!.Value.Y);
        Settle(window);
        Screenshots.Save(window, "what-it-adds-smallest-window");
    }

    [AvaloniaFact]
    public async Task AModWithHundreds_TakesALineUntilOpened_AndThenWrapsInsideTheSheet()
    {
        var hairs = string.Concat(Enumerable.Range(1, 800).Select(i => $"""<resource name="hf_har_many_{i:000}" cut="0" />"""));
        var (window, viewModel) = await OpenWithBraidsAsync();
        await _scenario.ImportAsync(viewModel, Path.Combine(Downloads, "Many Hairs.zip"), (GamePaths.ChargenMorphFileName, $"<morph_config><hairs><human_female>{hairs}</human_female></hairs></morph_config>"));
        OpenSheet(window, viewModel, "Many Hairs");

        var kind = Assert.Single(Kinds(window));
        Assert.Equal("800 hairstyles", kind.Header);
        Assert.InRange(Shown<StackPanel>(window, "WhatItAdds").Bounds.Height, 1, 120);
        Open(window, [kind]);

        var names = Assert.Single(Shown(window, "AddedNames"));
        Assert.StartsWith("Many 001, Many 002", names.Text, StringComparison.Ordinal);
        Assert.EndsWith("Many 200, and 600 more", names.Text, StringComparison.Ordinal); // The heading keeps the count.
        Assert.True(names.Bounds.Width <= Shown<Control>(window, "AboutSheet").Bounds.Width);
        Screenshots.Save(window, "what-it-adds-hundreds");
    }

    [AvaloniaFact]
    public async Task AnOpenFold_StaysOpen_WhenTheLibraryIsReadAgain()
    {
        var (window, viewModel) = await OpenWithBraidsAsync();
        var before = viewModel.Library.About.Mod!.Added;
        Open(window, [Kinds(window)[0]]);

        await _scenario.ImportAsync(viewModel, Path.Combine(Downloads, "Cloak.zip"), ("cloak.mmh", "made up"));
        Settle(window);

        Assert.Same(before, viewModel.Library.Mods.Single(m => m.Title == "Braids").Added);
        Assert.True(Kinds(window)[0].IsExpanded);
    }

    private Task<(MainWindow Window, MainWindowViewModel ViewModel)> OpenWithBraidsAsync(params (string Name, string Content)[] more) =>
        OpenWithBraidsAsync(_host, _scenario, more);

    private static List<string> Said(IReadOnlyList<ChargenMorphKindNames> kinds) =>
        [.. kinds.SelectMany(k => k.Groups.Select(g => $"{k.Heading} | {g.For} | {g.Text}"))];

    internal static List<Expander> Kinds(Window window) =>
        [.. window.GetVisualDescendants().OfType<Expander>().Where(e => e.Name == "AddedKind" && e.IsEffectivelyVisible)];

    internal static List<TextBlock> Shown(Window window, string name) =>
        [.. window.GetVisualDescendants().OfType<TextBlock>().Where(t => t.Name == name && t.IsEffectivelyVisible)];

    internal static List<string?> Texts(Window window, string name) => [.. Shown(window, name).Select(t => t.Text)];

    internal static void Open(Window window, List<Expander> kinds)
    {
        kinds.ForEach(k => k.IsExpanded = true);
        Settle(window);
    }

    internal static void OpenSheet(MainWindow window, MainWindowViewModel viewModel, string title)
    {
        viewModel.ModsTab.Library.About.OpenCommand.Execute(viewModel.Library.Mods.Single(m => m.Title == title));
        ModsTabScenario.Show<AboutModPanel>(window);
        Settle(window);
    }

    internal static void Settle(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    // The game's own copy is in the install, so Braids alone is counted, and named, against it.
    internal static async Task<(MainWindow Window, MainWindowViewModel ViewModel)> OpenWithBraidsAsync(
        AppTestHost host, ModsTabScenario scenario, params (string Name, string Content)[] more)
    {
        host.SeedRealisticInstall();
        host.FileSystem.AddFile(Path.Combine(GamePaths.CoreDataDirectory(AppTestHost.InstallDirectory), GamePaths.ChargenMorphFileName), new MockFileData(Game));
        var opened = await scenario.OpenAsync(seedInstall: false);
        await scenario.ImportAsync(opened.ViewModel, Path.Combine(Downloads, "Braids.zip"), [(GamePaths.ChargenMorphFileName, Braids), .. more]);
        OpenSheet(opened.Window, opened.ViewModel, "Braids");
        return opened;
    }
}
