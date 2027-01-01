using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using DAORework.App.Views;
using Xunit;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>The size the window opens at (P2.11-14): room for <i>Welcome</i>, and never more than the screen has.</summary>
public sealed class OpeningSizeTests
{
    // The owner's screen without its taskbar, at the three scalings P2.11-14 looks at; then a laptop's.
    [Theory]
    [InlineData(1920, 1032, 1, 1100, 760)]
    [InlineData(1920, 1032, 1.5, 1100, 648)]
    [InlineData(1920, 1032, 2, 944, 476)]
    [InlineData(1366, 720, 1, 1100, 680)]
    public void Fit_IsTheSizeWanted_OrWhatTheScreenHasRoomFor(int width, int height, double scaling, double fitWidth, double fitHeight) =>
        Assert.Equal(new Size(fitWidth, fitHeight), OpeningSize.Fit(new Size(1100, 760), new PixelSize(width, height), scaling));

    [AvaloniaFact]
    public async Task Welcome_ShowsItsLooksWhole_WithoutScrolling()
    {
        using var host = new AppTestHost();
        var (window, _) = await new FirstRunScenario(host).OpenAsync();

        var looks = Shown<ItemsControl>(window, "WelcomeLooks");
        var page = looks.GetVisualAncestors().OfType<ScrollViewer>().First();
        Assert.True(page.Extent.Height <= page.Viewport.Height, $"Welcome is {page.Extent.Height} tall, in {page.Viewport.Height}.");
    }
}
