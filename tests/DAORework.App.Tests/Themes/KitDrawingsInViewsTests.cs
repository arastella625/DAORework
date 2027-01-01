using System.Xml.Linq;
using Xunit;

namespace DAORework.App.Tests.Themes;

/// <summary>
/// Each emblem and small icon stands where it belongs (ADR-0067 §9): an icon with the class that colours it, and in
/// Troubleshooting with its own severity, and an emblem beside its own page's title. <see cref="OrnamentsTests"/> only says each
/// is drawn somewhere. Reads the App's sources, which tests may do.
/// </summary>
public sealed class KitDrawingsInViewsTests
{
    private static readonly Dictionary<string, string> _classes = new(StringComparer.Ordinal)
    {
        ["icon-ok@16"] = "Ok",
        ["icon-info@16"] = "Info",
        ["icon-folder@20"] = "Muted",
        ["icon-warning@16"] = "Warning",
        ["icon-error@16"] = "Error",
        ["icon-lock@16"] = "Muted",
        ["icon-undo@16"] = string.Empty, // In a button, so it has its words' colour.
    };

    private static readonly XElement[] _drawings = Directory
        .EnumerateFiles(Path.Combine(ViewsUseTokensTests.RepositoryRoot(), "src", "DAORework.App", "Views"), "*.axaml", SearchOption.AllDirectories)
        .SelectMany(file => XDocument.Load(file).Descendants().Where(element => element.Name.LocalName == "KitDrawing"))
        .ToArray();

    [Fact]
    public void EachIcon_HasItsOwnClass_AndShowsForItsOwnSeverity()
    {
        var icons = _drawings.Where(drawing => Of(drawing, "Mask").StartsWith("icon-", StringComparison.Ordinal)).ToList();

        Assert.NotEmpty(icons);
        Assert.All(icons, icon => Assert.Equal(_classes[Of(icon, "Mask")], Of(icon, "Classes")));
        var severities = icons.Where(icon => Of(icon, "IsVisible").Contains("SeverityConverters", StringComparison.Ordinal)).ToList();
        Assert.Equal(3, severities.Count);
        Assert.All(severities, icon => Assert.Contains($"SeverityConverters.Is{Of(icon, "Classes")}}}", Of(icon, "IsVisible"), StringComparison.Ordinal));
    }

    [Fact]
    public void EachTitlesEmblem_IsItsOwnPages()
    {
        var emblems = _drawings.Where(drawing => Of(drawing, "Mask").StartsWith("emblem-", StringComparison.Ordinal) && Of(drawing, "Name") != "CheckingEmblem").ToList(); // Home's stands for a check.

        Assert.NotEmpty(emblems);
        Assert.All(emblems, emblem =>
        {
            var title = Assert.IsType<XElement>(emblem.NextNode);
            Assert.Equal(("PageTitle", "PageTitle"), (Of(emblem, "Classes"), Of(title, "Classes")));
            Assert.Equal($"emblem-{Of(title, "Text").ToLowerInvariant()}@32", Of(emblem, "Mask"));
        });
    }

    private static string Of(XElement element, string attribute) => (string?)element.Attribute(attribute) ?? string.Empty;
}
