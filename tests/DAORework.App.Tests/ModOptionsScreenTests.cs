using System.IO.Abstractions.TestingHelpers;
using Avalonia.Headless.XUnit;
using DAORework.App.Views;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>A mod with options says so on its row, before picking exists (ADR-0053 §8, P2.6-83). The mods are made up.</summary>
public sealed class ModOptionsScreenTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly ModsTabScenario _scenario;

    public ModOptionsScreenTests()
    {
        _scenario = new ModsTabScenario(_host);
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task AModWithTwoChoices_SaysSoOnItsRow_AndAModWithoutSaysNothing()
    {
        var (window, viewModel) = await _scenario.OpenAsync();
        await _scenario.ImportAsync(
            viewModel,
            MockUnixSupport.Path(@"C:\Users\Me\Downloads\Two Handed Weapons.zip"),
            ("rules_core/Vanilla/rules_core.ncs", "vanilla"),
            ("rules_core/Combat Tweaks/rules_core.ncs", "tweaks"),
            ("rules_core/Combat Tweaks - Learned Forms/Full Abilities/rules_core.ncs", "full"),
            ("talent_singletarget/Vanilla/talent_singletarget.ncs", "vanilla"),
            ("talent_singletarget/Combat Tweaks/talent_singletarget.ncs", "tweaks"));
        await _scenario.ImportHairPackAsync(viewModel);
        var weapons = viewModel.Library.Mods.Single(m => m.Title == "Two Handed Weapons");
        var hair = viewModel.Library.Mods.Single(m => m.Title == "Hair Pack");

        Assert.Contains(
            "It comes with options: rules_core has 3 and talent_singletarget has 2. Turning it on asks which you want.",
            weapons.Notes);
        Assert.DoesNotContain(hair.Notes, n => n.StartsWith("It comes with", StringComparison.Ordinal));
        viewModel.ModsTab.Library.About.OpenCommand.Execute(weapons); // The note is under the mod's page's Details (ADR-0050 §3).
        viewModel.ModsTab.Library.About.ShowsDetails = true;
        ModsTabScenario.Show<AboutModPanel>(window);
        Screenshots.Save(window, "50-mod-options-note");
    }
}
