using System.IO.Abstractions.TestingHelpers;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Common;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>Turning on a mod with options asks for each pick, and <i>Apply</i> waits for them (ADR-0053 §5, P2.6-84). The mod is made up.</summary>
public sealed class PickOptionsScreenTests : IDisposable
{
    private const string Title = "Two Handed Weapons";

    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public PickOptionsScreenTests()
    {
        _scenario = new ModsTabScenario(_host);
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task TurningOn_AsksForEachChoice_AndOnlyThePicksGoIn()
    {
        var (window, viewModel) = await OpenWithWeaponsAsync();
        var activation = viewModel.ModsTab.Activation;

        await activation.ActivateCommand.ExecuteAsync(Weapons(viewModel));

        Assert.Equal("Two Handed Weapons comes with options.", Assert.Single(activation.Preview.Problems).Title);
        Assert.Equal(["Two Handed Weapons: rules_core", "Two Handed Weapons: talent_singletarget"], activation.Options.Choices.Select(c => c.Title));
        Assert.Equal(["Combat Tweaks", "Combat Tweaks / Full Abilities", "Vanilla"], activation.Options.Choices[0].Options.Select(o => o.Name));
        Assert.False(activation.CanApply);
        Assert.False(activation.CanLeaveOut);
        ModsTabScenario.Show<LibraryPanel>(window);
        Screenshots.Save(window, "51-pick-options");

        await PickAsync(activation, 0, "Combat Tweaks");
        Assert.False(activation.CanApply);
        await PickAsync(activation, 1, "Vanilla");

        Assert.Empty(activation.Preview.Problems);
        Assert.True(activation.CanApply);
        await activation.ApplyCommand.ExecuteAsync(null);

        Assert.False(activation.IsError, activation.StatusMessage);
        Assert.Equal("tweaks", _scenario.DeployedContent("rules_core.ncs"));
        Assert.Equal("vanilla talent", _scenario.DeployedContent("talent_singletarget.ncs"));
    }

    [AvaloniaFact]
    public async Task TurnedOffAndOnAgain_KeepsThePicks_AndAsksNothing()
    {
        var (_, viewModel) = await OpenWithWeaponsAsync();
        var activation = viewModel.ModsTab.Activation;
        await activation.ActivateCommand.ExecuteAsync(Weapons(viewModel));
        await PickAsync(activation, 0, "Vanilla");
        await PickAsync(activation, 1, "Combat Tweaks");
        await activation.ApplyCommand.ExecuteAsync(null);
        await activation.DeactivateCommand.ExecuteAsync(Weapons(viewModel));
        await activation.ApplyCommand.ExecuteAsync(null);

        await activation.ActivateCommand.ExecuteAsync(Weapons(viewModel));

        Assert.True(activation.CanApply);
        Assert.Equal(["Vanilla", "Combat Tweaks"], activation.Options.Choices.Select(c => c.Pick?.Name));
        await activation.ApplyCommand.ExecuteAsync(null);
        Assert.Equal("vanilla", _scenario.DeployedContent("rules_core.ncs"));
    }

    [AvaloniaFact]
    public async Task ChangingOptions_OfAModThatIsOn_SwapsOnlyThePickedCopies()
    {
        var (window, viewModel) = await OpenWithWeaponsAsync();
        var activation = viewModel.ModsTab.Activation;
        await activation.ActivateCommand.ExecuteAsync(Weapons(viewModel));
        await PickAsync(activation, 0, "Combat Tweaks");
        await PickAsync(activation, 1, "Vanilla");
        await activation.ApplyCommand.ExecuteAsync(null);
        Assert.True(Weapons(viewModel).IsActive && Weapons(viewModel).HasOptions);
        viewModel.ModsTab.Library.About.OpenCommand.Execute(Weapons(viewModel)); // Change options is on the mod's page (ADR-0050 §3).
        ModsTabScenario.Show<AboutModPanel>(window);
        Screenshots.Save(window, "52-change-options-button");
        Assert.True(window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "ChangeOptionsButton").IsVisible);

        await activation.ChangeOptionsCommand.ExecuteAsync(Weapons(viewModel));

        Assert.Equal("Change the options of Two Handed Weapons", activation.PlanTitle);
        Assert.Equal(["Combat Tweaks", "Vanilla"], activation.Options.Choices.Select(c => c.Pick?.Name));
        Assert.False(activation.CanApply); // Nothing to change until another option is picked.
        await PickAsync(activation, 0, "Combat Tweaks / Full Abilities");
        Assert.True(activation.CanApply);
        Screenshots.Save(window, "53-change-options");
        await activation.ApplyCommand.ExecuteAsync(null);

        Assert.False(activation.IsError, activation.StatusMessage);
        Assert.Equal("full", _scenario.DeployedContent("rules_core.ncs"));
        Assert.Equal("Changed the options of Two Handed Weapons", viewModel.Home.Last.Text); // It said "Changed no mods".
        Assert.Equal(Title, viewModel.Home.Last.Mod?.Title);
        Assert.Equal("vanilla talent", _scenario.DeployedContent("talent_singletarget.ncs"));
        await activation.ChangeOptionsCommand.ExecuteAsync(Weapons(viewModel));
        Assert.Equal(["Combat Tweaks / Full Abilities", "Vanilla"], activation.Options.Choices.Select(c => c.Pick?.Name));
    }

    [AvaloniaFact]
    public async Task AModWithoutOptions_IsTurnedOnAsBefore()
    {
        var (_, viewModel) = await OpenWithWeaponsAsync();
        await _scenario.ImportHairPackAsync(viewModel);

        await viewModel.ModsTab.Activation.ActivateCommand.ExecuteAsync(viewModel.Library.Mods.Single(m => m.Title == "Hair Pack"));

        Assert.False(viewModel.Library.Mods.Single(m => m.Title == "Hair Pack").HasOptions);

        Assert.Empty(viewModel.ModsTab.Activation.Options.Choices);
        Assert.True(viewModel.ModsTab.Activation.CanApply);
    }

    [AvaloniaFact]
    public async Task PicksMadeBeside_AModThatIsBlocked_SurviveTurningOnWithoutIt()
    {
        var (_, viewModel) = await OpenWithWeaponsAsync();
        await _scenario.ImportHairPackAsync(viewModel);
        var hair = viewModel.Library.Mods.Single(m => m.Title == "Hair Pack");
        _host.FileSystem.AddFile(Path.Combine(GamePaths.OverrideDirectory(_scenario.DocumentsDirectory), "DAORework", hair.Id, "hair_pack.dds"), new MockFileData("mine"));
        var activation = viewModel.ModsTab.Activation;
        await activation.PlanChangeAsync(Core.Mods.Planning.ModChangeKind.Activate, [hair, Weapons(viewModel)], TestContext.Current.CancellationToken);
        Assert.False(activation.CanLeaveOut); // The picks come first: leaving Hair Pack out wouldn't settle them.

        await PickAsync(activation, 0, "Vanilla");
        await PickAsync(activation, 1, "Vanilla");
        Assert.True(activation.CanLeaveOut);
        await activation.LeaveOutCommand.ExecuteAsync(null);

        Assert.True(activation.CanApply, string.Join(" | ", activation.Preview.Problems.Select(p => p.Title)));
        Assert.Equal(["Vanilla", "Vanilla"], activation.Options.Choices.Select(c => c.Pick?.Name));
    }

    private static LibraryModRow Weapons(MainWindowViewModel viewModel) => viewModel.Library.Mods.Single(m => m.Title == Title);

    private static async Task PickAsync(ModActivationViewModel activation, int choice, string option)
    {
        var row = activation.Options.Choices[choice];
        row.Pick = row.Options.Single(o => o.Name == option);
        await activation.RepickCommand.ExecutionTask!;
    }

    private async Task<(MainWindow Window, MainWindowViewModel ViewModel)> OpenWithWeaponsAsync()
    {
        var opened = await _scenario.OpenAsync();
        await _scenario.ImportAsync(
            opened.ViewModel,
            MockUnixSupport.Path(@"C:\Users\Me\Downloads\Two Handed Weapons.zip"),
            ("rules_core/Vanilla/rules_core.ncs", "vanilla"),
            ("rules_core/Combat Tweaks/rules_core.ncs", "tweaks"),
            ("rules_core/Combat Tweaks/Full Abilities/rules_core.ncs", "full"),
            ("talent_singletarget/Vanilla/talent_singletarget.ncs", "vanilla talent"),
            ("talent_singletarget/Combat Tweaks/talent_singletarget.ncs", "tweaks talent"));
        return opened;
    }
}
