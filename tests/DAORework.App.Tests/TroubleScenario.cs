using System.IO.Abstractions.TestingHelpers;
using Avalonia.Controls;
using Avalonia.Threading;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Mods.Planning;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>Four mods, all on, with Fixes shown: the start of every test of <i>When something goes wrong</i>.</summary>
internal sealed class TroubleScenario(AppTestHost host)
{
    /// <summary>Gets the Mods page scenario beneath, to import another mod.</summary>
    public ModsTabScenario Small { get; } = new(host);

    public static async Task StartAsync(TroubleViewModel trouble)
    {
        await trouble.StartCommand.ExecuteAsync(null);
        await trouble.Search.ApplyCommand.ExecuteAsync(null);
    }

    public static void Settle(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    public async Task<(MainWindow Window, MainWindowViewModel ViewModel)> OpenOnFixesAsync()
    {
        var opened = await Small.OpenAsync();
        var downloads = MockUnixSupport.Path(@"C:\Users\Me\Downloads");
        foreach (var (name, file) in new[] { ("Pretty", "pretty.dds"), ("Rules", "rules.gda"), ("Talk", "talk.ncs"), ("Skills", "skills.gda") })
        {
            await Small.ImportAsync(opened.ViewModel, Path.Combine(downloads, name + ".zip"), (file, name));
        }

        var activation = opened.ViewModel.ModsTab.Activation;
        await activation.PlanChangeAsync(ModChangeKind.Activate, [.. opened.ViewModel.Library.Mods], TestContext.Current.CancellationToken);
        await activation.ApplyCommand.ExecuteAsync(null);
        opened.ViewModel.SelectedPage = MainWindowViewModel.FixesPage;
        Settle(opened.Window);
        return opened;
    }

    public List<string> Placed() => [.. host.FileSystem.AllFiles.Where(f => f.Replace('\\', '/').Contains("override/DAORework", StringComparison.OrdinalIgnoreCase))]; // Either separator, as CI runs on Linux too.
}
