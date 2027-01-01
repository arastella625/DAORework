using System.IO.Abstractions.TestingHelpers;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>
/// <i>Arrange</i> with three mods on: Red Hair and the winner (Blue Hair, unless named) share hair.dds, and Lips, between
/// them, shares nothing, so it isn't listed.
/// </summary>
internal sealed class ArrangeScenario(ModsTabScenario scenario)
{
    public static string Downloads { get; } = MockUnixSupport.Path(@"C:\Users\Me\Downloads");

    public static async Task Settle(Window window, Func<bool> done)
    {
        for (var i = 0; i < 100 && !done(); i++)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
            Dispatcher.UIThread.RunJobs();
        }

        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    public static T Named<T>(Window window, string name)
        where T : Control => window.GetVisualDescendants().OfType<T>().First(c => c.Name == name);

    public static List<Button> Buttons(Window window, string name) => [.. window.GetVisualDescendants().OfType<Button>().Where(b => b.Name == name)];

    public static Control? Focused(Window window) => TopLevel.GetTopLevel(window)!.FocusManager!.GetFocusedElement() as Control;

    public async Task<(MainWindow Window, ArrangeList Arrange)> OpenAsync(string winner = "Blue Hair")
    {
        var (window, viewModel) = await scenario.OpenAsync();
        await scenario.ImportAsync(viewModel, Path.Combine(Downloads, "Red Hair.zip"), ("hair.dds", "red"));
        await scenario.ImportAsync(viewModel, Path.Combine(Downloads, "Lips.zip"), ("lips.dds", "lips"));
        await scenario.ImportAsync(viewModel, Path.Combine(Downloads, winner + ".zip"), ("hair.dds", "blue"));
        foreach (var name in new[] { "Red Hair", "Lips", winner })
        {
            await scenario.ActivateAsync(viewModel, name);
        }

        ModsTabScenario.Show<LoadOrderPanel>(window);
        window.Height = 900; // Every row in sight.
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs(); // What opening Arrange does next, as the window would before a press.
        return (window, viewModel.ModsTab.Arrange);
    }
}
