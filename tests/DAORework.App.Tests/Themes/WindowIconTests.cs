using System.Buffers.Binary;
using System.Xml.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using DAORework.App.Views;
using Xunit;

namespace DAORework.App.Tests.Themes;

/// <summary>
/// DAORework's own icon is on its windows and its .exe, at each size Windows asks for. A headless screenshot has no
/// title bar, so it can't show that one is missing.
/// </summary>
public sealed class WindowIconTests
{
    private static readonly string _app = Path.Combine(ViewsUseTokensTests.RepositoryRoot(), "src", "DAORework.App");

    [AvaloniaFact]
    public void EveryWindow_HasTheIcon()
    {
        var windows = typeof(MainWindow).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(Window)) && !type.IsAbstract).ToArray();

        Assert.Contains(typeof(MainWindow), windows);
        Assert.All(windows, type => Assert.NotNull(((Window)Activator.CreateInstance(type)!).Icon));
    }

    [Fact]
    public void TheProgram_HasTheIcon()
    {
        var project = XDocument.Load(Path.Combine(_app, "DAORework.App.csproj"));

        Assert.Equal(@"Assets\DAORework.ico", Assert.Single(project.Descendants("ApplicationIcon")).Value);
    }

    [Fact]
    public void TheIcon_HasEachSizeWindowsAsksFor()
    {
        var icon = File.ReadAllBytes(Path.Combine(_app, "Assets", "DAORework.ico"));
        var count = BinaryPrimitives.ReadUInt16LittleEndian(icon.AsSpan(4));
        var sizes = Enumerable.Range(0, count).Select(i => icon[6 + (16 * i)]).Select(side => side == 0 ? 256 : side); // An .ico writes 256 as 0.

        Assert.Equal([16, 20, 24, 32, 40, 48, 64, 128, 256], sizes.Order());
    }
}
