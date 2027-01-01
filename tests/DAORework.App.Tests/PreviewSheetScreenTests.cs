using System.IO.Abstractions.TestingHelpers;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.Controls;
using DAORework.App.Tests.Fakes;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Common;
using DAORework.Core.Mods.Planning;
using DAORework.Core.Mods.Safety;
using Xunit;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>Every preview on Mods in the window's middle, over all of it (P2.11-09, ADR-0066 §4).</summary>
public sealed class PreviewSheetScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task EachOne_IsClosedByEscapeAsByItsOwnCancel()
    {
        var (window, _) = await new ModsTabScenario(_host).OpenAsync();

        var sheets = Sheets(window);

        Assert.Equal(9, sheets.Count);
        Assert.All(sheets, sheet => Assert.Same(
            ((Card)sheet.Content!).GetLogicalDescendants().OfType<Button>().Single(button => button.Content is "Cancel").Command,
            sheet.CancelCommand));
        Assert.Equal(9, sheets.Select(sheet => sheet.CancelCommand).Distinct().Count());
    }

    [AvaloniaFact]
    public async Task SixtyMods_WithDetailsOpen_FitTheSmallestWindow_ButtonsAndAll()
    {
        var (window, viewModel) = await new RealScaleScenario(_host).OpenAsync();
        (window.Width, window.Height) = (720, 480);
        viewModel.SelectedPage = MainWindowViewModel.ModsPage;
        viewModel.ModsTab.Selection.SelectAllCommand.Execute(null);

        await viewModel.ModsTab.Selection.ActivateSelectedCommand.ExecuteAsync(null);
        viewModel.ModsTab.Activation.Preview.ShowDetails = true;
        Settle(window);

        var card = AssertFits(window, "PlanPreview");
        Assert.Equal(new Size(720, 480), card.FindAncestorOfType<AskSheet>()!.Bounds.Size); // Over the header and the footer too.
        Assert.Equal(5, Shown<ItemsControl>(window, "PlanMods").ItemCount); // A few pictures, not sixty.
        Assert.Equal("LeaveOutButton", Focused(window).Name);
    }

    [AvaloniaFact]
    public async Task ItSaysWhatCharacterCreationWillHave_OnlyAsAModIsTurnedOn()
    {
        var scenario = new ModsTabScenario(_host);
        var (window, viewModel) = await scenario.OpenAsync();
        foreach (var hair in new[] { "long", "short" })
        {
            var download = MockUnixSupport.Path($@"C:\Users\Me\Downloads\{hair}.zip");
            await scenario.ImportAsync(viewModel, download, (GamePaths.ChargenMorphFileName, MadeUpDownloads.Morph($"hm_har_{hair}")), ($"hm_har_{hair}_0.mmh", "mesh"));
        }

        viewModel.SelectedPage = MainWindowViewModel.ModsPage;
        var activation = viewModel.ModsTab.Activation;
        await activation.PlanChangeAsync(ModChangeKind.Activate, [.. viewModel.Library.Mods], TestContext.Current.CancellationToken);
        Settle(window);
        Assert.Equal("Character creation will have 2 more hairstyles.", Shown<TextBlock>(window, "PlanGain").Text);
        await activation.ApplyCommand.ExecuteAsync(null);

        await activation.DeactivateCommand.ExecuteAsync(viewModel.Library.Mods[0]);
        Assert.Null(activation.Preview.Gain);
        Assert.Single(activation.Preview.Mods);
    }

    [AvaloniaFact]
    public async Task PickingAnOption_PlansAgain_AndLeavesTheKeyboardInItsBox()
    {
        var scenario = new ModsTabScenario(_host);
        var (window, viewModel) = await scenario.OpenAsync();
        await scenario.ImportAsync(
            viewModel,
            MockUnixSupport.Path(@"C:\Users\Me\Downloads\Two Handed Weapons.zip"),
            ("rules_core/Vanilla/rules_core.ncs", "vanilla"),
            ("rules_core/Combat Tweaks/rules_core.ncs", "tweaks"),
            ("talent_singletarget/Vanilla/talent_singletarget.ncs", "vanilla talent"),
            ("talent_singletarget/Combat Tweaks/talent_singletarget.ncs", "tweaks talent"));
        viewModel.SelectedPage = MainWindowViewModel.ModsPage;
        var activation = viewModel.ModsTab.Activation;

        await activation.ActivateCommand.ExecuteAsync(viewModel.Library.Mods.Single());
        Settle(window);
        var boxes = window.GetVisualDescendants().OfType<ComboBox>().Where(box => box.Name == "OptionPick").ToList();
        Assert.Equal(2, boxes.Count);
        Assert.Same(boxes[0], Focused(window)); // What has to be answered first.

        boxes[1].Focus();
        boxes[1].SelectedIndex = 0;
        await activation.RepickCommand.ExecutionTask!;
        Settle(window);

        Assert.Same(activation.Options.Choices[1], Assert.IsType<ComboBox>(Focused(window)).DataContext);
        Assert.Equal("Two Handed Weapons: talent_singletarget", ControlAutomationPeer.CreatePeerForElement(Focused(window)).GetName());

        var profile = activation.ProfileName;
        activation.ProfileName = "gone"; // So the next plan fails.
        activation.Options.Choices[0].Pick = activation.Options.Choices[0].Options[0];
        await activation.RepickCommand.ExecutionTask!;
        Settle(window);
        Assert.Equal(activation.StatusMessage, Shown<TextBlock>(window, "PlanStatus").Text);
        Assert.NotEmpty(activation.StatusMessage);

        activation.ProfileName = profile;
        activation.Options.Choices[0].Pick = activation.Options.Choices[0].Options[1];
        await activation.RepickCommand.ExecutionTask!;
        Settle(window);
        Assert.False(Find<TextBlock>(window, "PlanStatus").IsVisible);
        Assert.True(activation.CanApply);
    }

    [AvaloniaFact]
    public async Task AModThatRunsInTheGame_StartsOnTheTickItWaitsFor()
    {
        _host.Scanner.Result = new MalwareScan(MalwareScanStatus.NoThreatFound, "No threats found by Defender.");
        var scenario = new ModsTabScenario(_host);
        var (window, viewModel) = await scenario.OpenAsync();
        _host.FileSystem.AddFile(GamePaths.GameExecutable(AppTestHost.InstallDirectory), new MockFileData(FixFixtures.Executable()));
        await scenario.ImportAsync(viewModel, MockUnixSupport.Path(@"C:\Users\Me\Downloads\DAO Lib.zip"), ("bin_ship/dinput8.dll", GameProgramScreenTests.Dll()));
        viewModel.SelectedPage = MainWindowViewModel.ModsPage;
        Settle(window);
        var turnOn = window.GetVisualDescendants().OfType<Button>().First(button => button.Classes.Contains("switch") && button.IsEffectivelyVisible);

        await PressAsync(window, turnOn, () => viewModel.ModsTab.Programs is { Title: not null, IsBusy: false });

        Assert.Equal("TrustBox", Focused(window).Name);
        (window.Width, window.Height) = (720, 480);
        Settle(window);
        AssertFits(window, "ProgramPlan");
        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Settle(window);
        Assert.Null(viewModel.ModsTab.Programs.Title);
        Assert.Same(turnOn, Focused(window));
    }

    [AvaloniaFact]
    public async Task ArrangesOwn_StaysUnderTheList_WhichCanStillBeUsed()
    {
        var (window, viewModel) = await new RealScaleScenario(_host).OpenAsync();
        var order = viewModel.ModsTab.LoadOrder;
        ModsTabScenario.Show<LoadOrderPanel>(window);

        await order.MoveToPlaceAsync(order.Order[0], order.Order.Count - 1);
        Settle(window);

        var bar = Shown<Card>(window, "OrderPlan");
        Assert.Null(bar.FindAncestorOfType<AskSheet>());
        Assert.DoesNotContain(Sheets(window), sheet => sheet.IsVisible);
        var list = window.GetVisualDescendants().OfType<LoadOrderPanel>().Single().FindAncestorOfType<ScrollViewer>()!;
        Assert.True(list.TranslatePoint(new Point(0, list.Bounds.Height), window)!.Value.Y <= bar.TranslatePoint(default, window)!.Value.Y);
    }

    private static Card AssertFits(Window window, string name)
    {
        var card = Shown<Card>(window, name);
        Assert.True(new Rect(window.ClientSize).Contains(new Rect(card.TranslatePoint(default, window)!.Value, card.Bounds.Size)));
        return card;
    }

    private static List<AskSheet> Sheets(Window window) =>
        [.. window.GetVisualDescendants().OfType<PreviewSheet>().Single().GetVisualDescendants().OfType<AskSheet>()];

    private static Control Focused(Window window) => Assert.IsAssignableFrom<Control>(window.FocusManager?.GetFocusedElement());

    private static void Settle(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }
}
