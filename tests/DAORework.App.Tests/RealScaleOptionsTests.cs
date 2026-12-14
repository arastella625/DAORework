using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Mods.Library;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>Options inside a mod on a library the size of the owner's (ADR-0053, P2.6-83 to P2.6-85).</summary>
public sealed class RealScaleOptionsTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly RealScaleScenario _scenario;

    public RealScaleOptionsTests()
    {
        _scenario = new RealScaleScenario(_host);
    }

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task OnlyTheModWithOptions_SaysSo_AtTheSmallestSize()
    {
        var (window, viewModel) = await OpenAsync();

        var withOptions = viewModel.Library.Mods.Where(m => m.Notes.Any(n => n.StartsWith("It comes with", StringComparison.Ordinal))).ToList();

        Assert.Equal("Texture Options", Assert.Single(withOptions).Title);
        Assert.Contains("It comes with 2 options.", withOptions[0].Notes.Single(n => n.StartsWith("It comes", StringComparison.Ordinal)), StringComparison.Ordinal);
        viewModel.ModsTab.Library.About.OpenCommand.Execute(withOptions[0]); // The note is under the mod's page's Details (ADR-0050 §3).
        viewModel.ModsTab.Library.About.ShowsDetails = true;
        ModsTabScenario.Show<AboutModPanel>(window);
        Screenshots.Save(window, "real-scale-07-mod-options");
    }

    [AvaloniaFact]
    public async Task TurningItOn_AndChangingIt_AmongSevenOthers_ShowsThePicker_AndApplyInView()
    {
        var (window, viewModel) = await OpenAsync();
        var activation = viewModel.ModsTab.Activation;
        var row = viewModel.Library.Mods.Single(m => m.Title == "Texture Options");

        await activation.ActivateCommand.ExecuteAsync(row);
        var choice = Assert.Single(activation.Options.Choices);
        Assert.Equal("Texture Options", choice.Title);
        choice.Pick = choice.Options.Single(o => o.Name == "Soft");
        await activation.RepickCommand.ExecutionTask!;
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();

        Assert.True(activation.CanApply, string.Join(" | ", activation.Preview.Problems.Select(p => p.Title)));
        var apply = window.GetLogicalDescendants().OfType<Button>().First(b => b.Name == "ApplyPlanButton");
        Assert.InRange(apply.TranslatePoint(default, window)!.Value.Y + apply.Bounds.Height, 0, 480);
        Screenshots.Save(window, "real-scale-08-pick-options");
        await activation.ApplyCommand.ExecuteAsync(null);
        Assert.False(activation.IsError, activation.StatusMessage);
        Assert.Contains("texture-options-1", activation.ActiveModIds);

        await activation.ChangeOptionsCommand.ExecuteAsync(viewModel.Library.Mods.Single(m => m.Title == "Texture Options"));
        choice = Assert.Single(activation.Options.Choices);
        Assert.Equal("Soft", choice.Pick?.Name);
        choice.Pick = choice.Options.Single(o => o.Name == "Sharp");
        await activation.RepickCommand.ExecutionTask!;
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        Assert.True(activation.CanApply, string.Join(" | ", activation.Preview.Problems.Select(p => p.Title)));
        Assert.InRange(apply.TranslatePoint(default, window)!.Value.Y + apply.Bounds.Height, 0, 480);
        Screenshots.Save(window, "real-scale-09-change-options");
    }

    private async Task<(MainWindow Window, MainWindowViewModel ViewModel)> OpenAsync()
    {
        var pack = RealScaleLibrary.Entries.First(e => e.Mod.Name == "Big Texture Pack");
        var files = pack.Mod.Files.Take(40).ToList();
        var others = pack.Mod.Files.Skip(40).Take(40).ToList(); // Other contents, under the same names.
        IReadOnlyList<LibraryModFile> versions =
        [
            .. files.Select(f => f with { RelativePath = $"Texture Options/Sharp/{FileName(f)}" }),
            .. files.Zip(others, (f, o) => o with { RelativePath = $"Texture Options/Soft/{FileName(f)}" }),
        ];
        var mod = pack.Mod with { Id = "texture-options-1", Name = "Texture Options", Files = versions };
        var opened = await _scenario.OpenAsync(extra: [pack with { Mod = mod }]);
        opened.Window.Width = 720;
        opened.Window.Height = 480;
        return opened;
    }

    private static string FileName(LibraryModFile file) => file.RelativePath[(file.RelativePath.LastIndexOf('/') + 1)..];
}
