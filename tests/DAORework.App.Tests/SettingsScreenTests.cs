using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Diagnostics;
using DAORework.Core.Support;
using Xunit;
using static DAORework.App.Tests.ArrangeScenario;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>Settings (M7, ADR-0066 §6): its parts down the side, one shown at a time, and what Troubleshooting says and copies.</summary>
public sealed class SettingsScreenTests : IDisposable
{
    private static readonly (SettingsPart Part, Type View, string Shot)[] _parts =
    [
        (SettingsPart.Look, typeof(LookPart), "settings-look-part"),
        (SettingsPart.ThisWindow, typeof(ThisWindowPart), "settings-this-window"),
        (SettingsPart.NewDownloads, typeof(NewDownloadsSettingsPanel), "settings-new-downloads"),
        (SettingsPart.GameFolders, typeof(ProfilePage), "settings-game-folders"),
        (SettingsPart.Troubleshooting, typeof(TroubleshootingPart), "settings-troubleshooting"),
    ];

    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public SettingsScreenTests()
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
    public async Task TheRail_ListsTheFiveParts_AndShowsOneAtATime()
    {
        var (window, viewModel) = await OpenOnSettingsAsync();
        var rail = Shown<ListBox>(window, "SettingsRail");

        Assert.Equal(["Look", "This window", "New downloads", "Game folders", "Troubleshooting"], rail.Items.Cast<string>());
        foreach (var (part, view, shot) in _parts)
        {
            rail.SelectedIndex = (int)part;
            Settle(window);

            Assert.Equal(part, viewModel.Settings.Part);
            Assert.Equal([view], Parts(window).Where(shown => shown.IsEffectivelyVisible).Select(shown => shown.GetType()));
            Screenshots.Save(window, shot);
        }
    }

    [AvaloniaFact]
    public async Task PressingThePartShown_KeepsItShown()
    {
        var (window, viewModel) = await OpenOnSettingsAsync();
        viewModel.Settings.Part = SettingsPart.GameFolders;

        viewModel.Settings.PartIndex = -1; // What the rail asks when its picked item is pressed again.

        Assert.Equal(SettingsPart.GameFolders, viewModel.Settings.Part);
        Assert.Equal((int)SettingsPart.GameFolders, Shown<ListBox>(window, "SettingsRail").SelectedIndex);
    }

    [AvaloniaFact]
    public async Task Troubleshooting_SaysWhatsWrongFirst_ThenWhatsFine_WithCheckAgain()
    {
        var (window, viewModel) = await OpenOnSettingsAsync(SettingsPart.Troubleshooting);
        var check = viewModel.Diagnostics;

        Assert.Same(check.RunDiagnosticsCommand, Shown<Button>(window, "RunButton").Command);
        await check.RunDiagnosticsCommand.ExecuteAsync(null);
        Settle(window);

        var outcome = Assert.IsType<CheckOutcome>(check.Outcome);
        Assert.NotEmpty(check.Issues);
        Assert.Equal(check.Issues.Count, outcome.Wrong.Concat(outcome.Fine).Sum(line => line.Found.Count)); // This check's, every one of them.
        Assert.All(outcome.Wrong, line => Assert.NotEqual(DiagnosticSeverity.Info, line.Severity));
        Assert.All(outcome.Fine, line => Assert.Equal(DiagnosticSeverity.Info, line.Severity));
        Assert.Equal(outcome.Wrong.Count, Named<ItemsControl>(window, "Issues").ItemCount);
        Assert.Equal(outcome.Fine.Count, Shown<ItemsControl>(window, "FineChecks").ItemCount);
        Assert.Equal(outcome.Headline, Shown<TextBlock>(window, "CheckHeadline").Text);
        Assert.All(window.GetVisualDescendants().OfType<TextBlock>().Where(text => text.Name == "CheckSays"), text => Assert.DoesNotContain("DAO_", text.Text, StringComparison.Ordinal)); // Codes are under Details.
        Assert.Equal(outcome.HasWrong, Named<Expander>(window, "CheckDetails").IsVisible);
        Assert.All(outcome.Wrong.SelectMany(line => line.Codes), code => Assert.Contains(code, outcome.WrongDetails, StringComparison.Ordinal));
        Assert.Contains(check.Issues, issue => issue.Message.Contains(_host.KnownFolders.UserProfile, StringComparison.Ordinal)); // The check's own words name it.
        Assert.All(outcome.Wrong.Concat(outcome.Fine), line => Assert.DoesNotContain(_host.KnownFolders.UserProfile, line.Details, StringComparison.Ordinal)); // Selectable on screen (#415).
        var wrong = Named<ItemsControl>(window, "Issues");
        Assert.True(wrong.TranslatePoint(default, window)!.Value.Y < Shown<ItemsControl>(window, "FineChecks").TranslatePoint(default, window)!.Value.Y); // Both are on the page.
        Screenshots.Save(window, "settings-troubleshooting-checked");
    }

    [AvaloniaFact]
    public async Task FindTheProblemMod_GoesToFixes_WhereItLives()
    {
        var (window, viewModel) = await OpenOnSettingsAsync(SettingsPart.Troubleshooting);
        var button = Shown<Button>(window, "GoToFixesButton");

        Assert.Same(viewModel.Home.OpenCommand, button.Command);
        await viewModel.Home.OpenCommand.ExecuteAsync(button.CommandParameter);

        Assert.Equal(MainWindowViewModel.FixesPage, viewModel.SelectedPage);
    }

    [AvaloniaFact]
    public async Task CopyDetails_PutsTheFoldersModsAndLastCheckOnTheClipboard_AndSendsNothing()
    {
        var (window, viewModel) = await OpenOnSettingsAsync(SettingsPart.Troubleshooting);
        await _scenario.ImportHairPackAsync(viewModel);
        await _scenario.ActivateHairPackAsync(viewModel);
        await viewModel.Diagnostics.RunDiagnosticsCommand.ExecuteAsync(null);
        var button = Shown<Button>(window, "CopyDetailsButton");

        Assert.Equal(PathRedactor.WhatStays, Shown<TextBlock>(window, "HelpWhatStays").Text);
        Assert.Same(viewModel.Settings.Help.CopyCommand, button.Command);
        Assert.Same(viewModel.Diagnostics, button.CommandParameter);
        await viewModel.Settings.Help.CopyCommand.ExecuteAsync(viewModel.Diagnostics);
        Settle(window);

        var copied = Assert.IsType<string>(_host.Clipboard.Text);
        Assert.Contains("Profile: Default", copied, StringComparison.Ordinal);
        Assert.Contains("1 mod on:\n- Hair Pack", copied.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        var said = viewModel.Diagnostics.Issues.First(issue => !issue.Message.Contains(_host.KnownFolders.UserProfile, StringComparison.Ordinal));
        Assert.Contains($"{said.Message} ({said.Code})", copied, StringComparison.Ordinal);
        Assert.DoesNotContain(_host.KnownFolders.UserProfile, copied, StringComparison.Ordinal);
        Assert.Contains(PathRedactor.Placeholder, copied, StringComparison.Ordinal);
        Assert.Null(_host.UriLauncher.LastUri); // Nothing is sent.
        Assert.Equal("Copied. Paste it wherever you're asking for help.", Shown<TextBlock>(window, "HelpStatus").Text);
    }

    [AvaloniaFact]
    public async Task ReportABug_SavesTheOneFile()
    {
        var (window, viewModel) = await OpenOnSettingsAsync(SettingsPart.Troubleshooting);
        var button = Shown<Button>(window, "BundleButton");
        Assert.Same(viewModel.Diagnostics.ExportSupportBundleCommand, button.Command);
        Assert.Equal(PathRedactor.WhatStays, Shown<TextBlock>(window, "BundleWhatStays").Text);

        await viewModel.Diagnostics.ExportSupportBundleCommand.ExecuteAsync(null);
        Settle(window);

        Assert.False(viewModel.Diagnostics.BundleFailed, viewModel.Diagnostics.BundleMessage);
        Assert.EndsWith("Look through it before you share it.", Shown<TextBlock>(window, "BundleStatus").Text, StringComparison.Ordinal); // Where: SettingsAnswersTests.
        Assert.True(Shown<Expander>(window, "BundleDetails").IsEffectivelyVisible); // The path is behind Details.
        Assert.EndsWith("DAORework sends it nowhere: you choose who gets it.", Shown<TextBlock>(window, "BundleWords").Text, StringComparison.Ordinal); // A desktop OneDrive keeps is sent on.
        button.FindAncestorOfType<ScrollViewer>()!.ScrollToEnd();
        Settle(window);
        Screenshots.Save(window, "settings-troubleshooting-help");
    }

    [AvaloniaFact]
    public async Task CheckAgain_HidesTheLastChecksDetails_WhileItChecks()
    {
        var (window, viewModel) = await OpenOnSettingsAsync(SettingsPart.Troubleshooting);
        var check = viewModel.Diagnostics;
        await check.RunDiagnosticsCommand.ExecuteAsync(null);
        Settle(window);
        Assert.True(check.Outcome?.HasWrong);
        Assert.True(Named<Expander>(window, "CheckDetails").IsVisible);

        var again = check.RunDiagnosticsCommand.ExecuteAsync(null);
        Assert.True(check.RunDiagnosticsCommand.IsRunning);
        Assert.False(Named<Expander>(window, "CheckDetails").IsVisible); // As what's wrong and what's fine are.
        await again;
        Settle(window);
        Assert.True(Named<Expander>(window, "CheckDetails").IsVisible);
    }

    [AvaloniaFact]
    public async Task ThisWindow_HasMotionAndTheGuide_AndNoSoundBefore1Point0()
    {
        var (window, viewModel) = await OpenOnSettingsAsync(SettingsPart.ThisWindow);

        Assert.Same(viewModel.Home.Guide.ShowAgainCommand, Shown<Button>(window, "ShowGuideAgainButton").Command);
        Assert.Equal(MotionViewModel.Choices, Shown<ComboBox>(window, "MotionPicker").Items.Cast<string>());
        Assert.DoesNotContain(Parts(window).OfType<ThisWindowPart>().Single().GetLogicalDescendants().OfType<TextBlock>(), text => text.Text is "Sound" or "Music");
    }

    [AvaloniaFact]
    public async Task NewDownloads_IsASwitch_ThatTurnsItOnAndOff()
    {
        var (window, viewModel) = await OpenOnSettingsAsync(SettingsPart.NewDownloads);
        var settings = viewModel.ModsTab.NewDownloads.Settings;
        var wasOn = settings.Enabled;

        await PressAsync(window, wasOn ? "DownloadsOff" : "DownloadsOn", () => settings.Enabled != wasOn);

        Assert.NotEqual(wasOn, settings.Enabled);
        Assert.Equal(settings.FolderText, ToolTip.GetTip(Shown<TextBlock>(window, "DownloadsFolder"))); // The path itself is behind its tip.
    }

    [AvaloniaFact]
    public async Task GameFolders_SayWhereTheGameIs_AndFindThemAgain()
    {
        var (window, viewModel) = await OpenOnSettingsAsync(SettingsPart.GameFolders);

        Assert.Equal(viewModel.Profile.Paths.InstallDirectory, Shown<SelectableTextBlock>(window, "InstallDirectory").Text);
        Assert.Same(viewModel.Profile.Installs.DetectCommand, Shown<Button>(window, "DetectButton").Command);
        Assert.False(Shown<Expander>(window, "ProgramsDetails").IsExpanded); // The programs are behind Details.
    }

    [AvaloniaFact]
    public async Task InEveryLook_EveryPartReads()
    {
        var (window, viewModel) = await OpenOnSettingsAsync();
        foreach (var look in AppThemes.All)
        {
            Switcher.Apply(look);
            foreach (var (part, view, _) in _parts)
            {
                viewModel.Settings.Part = part;
                Settle(window);
                Assert.True(Parts(window).Single(shown => shown.GetType() == view).IsEffectivelyVisible, $"{look.Id} {part}");
            }

            viewModel.Settings.Part = SettingsPart.Look;
            Settle(window);
            Screenshots.Save(window, $"settings-{look.Id}");
        }
    }

    [AvaloniaFact]
    public async Task AtTheSmallestWindow_EveryPartsFirstButton_CanBeReached()
    {
        var (window, viewModel) = await OpenOnSettingsAsync();
        (window.Width, window.Height) = (720, 480); // The window's least size.
        foreach (var (part, name) in new[]
        {
            (SettingsPart.Look, "MakeYourOwnButton"), (SettingsPart.ThisWindow, "ShowGuideAgainButton"), (SettingsPart.NewDownloads, "DownloadsFolderButton"),
            (SettingsPart.GameFolders, "ChooseInstallButton"), (SettingsPart.Troubleshooting, "RunButton"),
        })
        {
            viewModel.Settings.Part = part;
            Settle(window);
            var button = Shown<Button>(window, name);
            button.BringIntoView();
            Settle(window);
            Assert.True(new Rect(window.ClientSize).Contains(new Rect(button.TranslatePoint(default, window)!.Value, button.Bounds.Size)), name); // Laid out above.
        }

        viewModel.Settings.Part = SettingsPart.Look;
        Settle(window);
        Screenshots.Save(window, "settings-smallest-window");
    }

    private static List<Control> Parts(Window window) =>
        [.. window.GetVisualDescendants().OfType<Control>().Where(control => control is LookPart or ThisWindowPart or NewDownloadsSettingsPanel or ProfilePage or TroubleshootingPart)];

    private static void Settle(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private async Task<(MainWindow Window, MainWindowViewModel ViewModel)> OpenOnSettingsAsync(SettingsPart part = SettingsPart.Look)
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        viewModel.SelectedPage = MainWindowViewModel.SettingsPage;
        viewModel.Settings.Part = part;
        Settle(window);
        return (window, viewModel);
    }
}
