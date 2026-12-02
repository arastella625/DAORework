using Avalonia.Headless.XUnit;
using DAORework.App.Views;
using DAORework.Core.Mods.Library;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>Options inside a mod on a library the size of the owner's (ADR-0053, P2.6-83): only the mod with options says so.</summary>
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
        var pack = RealScaleLibrary.Entries.First(e => e.Mod.Name == "Big Texture Pack");
        var files = pack.Mod.Files.Take(40).ToList();
        var others = pack.Mod.Files.Skip(40).Take(40).ToList(); // Other contents, under the same names.
        IReadOnlyList<LibraryModFile> versions =
        [
            .. files.Select(f => f with { RelativePath = $"Texture Options/Sharp/{FileName(f)}" }),
            .. files.Zip(others, (f, o) => o with { RelativePath = $"Texture Options/Soft/{FileName(f)}" }),
        ];
        var mod = pack.Mod with { Id = "texture-options-1", Name = "Texture Options", Files = versions };
        var (window, viewModel) = await _scenario.OpenAsync(extra: [pack with { Mod = mod }]);
        window.Width = 720;
        window.Height = 480;

        var withOptions = viewModel.Library.Mods.Where(m => m.Notes.Any(n => n.StartsWith("It comes with", StringComparison.Ordinal))).ToList();

        Assert.Equal("Texture Options", Assert.Single(withOptions).Title);
        Assert.Contains("It comes with 2 options.", withOptions[0].Notes.Single(n => n.StartsWith("It comes", StringComparison.Ordinal)), StringComparison.Ordinal);
        withOptions[0].IsExpanded = true;
        viewModel.ModsTab.Filter.SearchText = "texture options";
        ModsTabScenario.Show<LibraryPanel>(window);
        Screenshots.Save(window, "real-scale-07-mod-options");
    }

    private static string FileName(LibraryModFile file) => file.RelativePath[(file.RelativePath.LastIndexOf('/') + 1)..];
}
