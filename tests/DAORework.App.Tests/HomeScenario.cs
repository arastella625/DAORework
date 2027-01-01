using System.IO.Abstractions.TestingHelpers;
using System.Reflection;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Common;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>Home with Hair Pack in the Library and the game without the 4 GB patch, and how its tests find and press what it shows.</summary>
internal sealed class HomeScenario(AppTestHost host)
{
    public ModsTabScenario Mods { get; } = new(host);

    /// <summary>Opens Home with nothing to take over first, Hair Pack on or off, and the guide skipped unless it's wanted.</summary>
    public async Task<(MainWindow Window, MainWindowViewModel ViewModel)> OpenAsync(bool turnedOn = true, bool skipGuide = true)
    {
        host.SeedRealisticInstall();
        host.FileSystem.Directory.Delete(GamePaths.OverrideDirectory(Mods.DocumentsDirectory), recursive: true);
        host.FileSystem.AddFile(GamePaths.GameExecutable(AppTestHost.InstallDirectory), new MockFileData(FixFixtures.Executable()));
        var (window, viewModel) = await Mods.OpenAsync(seedInstall: false);
        await Mods.ImportHairPackAsync(viewModel);
        if (turnedOn)
        {
            await Mods.ActivateHairPackAsync(viewModel);
        }

        await viewModel.CheckingGame;
        if (skipGuide)
        {
            await viewModel.Home.Guide.SkipCommand.ExecuteAsync(null);
        }

        viewModel.SelectedPage = MainWindowViewModel.HomePage;
        window.UpdateLayout();
        return (window, viewModel);
    }

    public static T Find<T>(Window window, string name)
        where T : Control =>
        window.GetVisualDescendants().OfType<T>().Single(control => control.Name == name);

    /// <summary>Finds the one that shows: the window has a sheet each for mods and fixes, and only the one that asks does.</summary>
    public static T Shown<T>(Window window, string name)
        where T : Control =>
        window.GetVisualDescendants().OfType<T>().Single(control => control.Name == name && control.IsEffectivelyVisible);

    /// <summary>Presses a button with the keyboard, and waits for <paramref name="until"/>, since what it starts may read a file first.</summary>
    public static Task PressAsync(Window window, string name, Func<bool>? until = null)
    {
        window.UpdateLayout();
        return PressAsync(window, Shown<Button>(window, name), until);
    }

    public static async Task PressAsync(Window window, Button button, Func<bool>? until = null)
    {
        button.Focus();
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        await UntilAsync(until ?? (() => true));
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    public static async Task UntilAsync(Func<bool> so)
    {
        for (var tries = 0; !so() && tries < 200; tries++)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        Assert.True(so());
    }

    /// <summary>Sends what Windows would: the headless host never takes a window's focus away, and Avalonia keeps the callbacks to itself.</summary>
    public static void FromWindows(Window window, string callback) =>
        ((Action)typeof(IWindowBaseImpl).GetProperty(callback, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!.GetValue(window.PlatformImpl)!)();
}
