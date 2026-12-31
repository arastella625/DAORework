using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DAORework.App.Composition;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Nexus;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace DAORework.App.Tests;

/// <summary><i>Check with Nexus</i> in the test build for Nexus, against a made-up Nexus, and its absence everywhere else (ADR-0074).</summary>
public sealed class NexusCheckScreenTests : IDisposable, INexusFileLookup
{
    private readonly AppTestHost _host;
    private readonly List<string> _asked = [];
    private Func<string, Result<NexusReply>> _reply = _ => Result.Success(new NexusReply([]));
    private long _size;

    public NexusCheckScreenTests()
    {
        FriendlyTimeConverter.Clock = TimeProvider.System; // As the app does when it starts.
        _host = new AppTestHost(services => services.AddNexusCheck().Replace(ServiceDescriptor.Singleton<INexusFileLookup>(this)));
    }

    public void Dispose()
    {
        FriendlyTimeConverter.Clock = null;
        _host.Dispose();
    }

    [AvaloniaFact]
    public async Task TheFirstPress_SaysWhatIsSent_AndNotNowSendsNothing()
    {
        var (window, nexus) = await OpenHairPackAsync();

        await nexus.CheckCommand.ExecuteAsync(null);
        Settle(window);
        Assert.True(Find<Control>(window, "NexusQuestionCard").IsEffectivelyVisible);
        Screenshots.Save(window, "nexus-question");
        nexus.NotNowCommand.Execute(null);
        Settle(window);

        Assert.False(nexus.IsAsking);
        Assert.False(nexus.IsAllowed);
        Assert.Empty(_asked);
    }

    [AvaloniaFact]
    public async Task Check_AsksOnce_AndTheNextPressAsksWithoutTheQuestion()
    {
        Answers("VERIFIED");
        var (window, nexus) = await OpenHairPackAsync();

        await nexus.CheckCommand.ExecuteAsync(null);
        await nexus.AgreeCommand.ExecuteAsync(null);
        Settle(window);

        Assert.Single(_asked);
        Assert.Equal("This is the same file as Hair Pack 1.0 on Nexus. Nexus's virus scan found nothing.", Find<TextBlock>(window, "NexusAnswerText").Text);
        Assert.False(Find<Control>(window, "NexusQuarantineButtons").IsEffectivelyVisible);
        Screenshots.Save(window, "nexus-same-file");

        await nexus.CheckCommand.ExecuteAsync(null);
        Assert.False(nexus.IsAsking);
        Assert.Equal(2, _asked.Count);
    }

    [AvaloniaFact]
    public async Task AQuarantinedFile_WarnsWithTheWaysOut()
    {
        Answers("QUARANTINED");
        var (window, nexus) = await OpenHairPackAsync();
        await nexus.AgreeCommand.ExecuteAsync(null);
        Settle(window);
        Screenshots.Save(window, "nexus-quarantined");

        Assert.True(Find<Button>(window, "NexusRemove").IsEffectivelyVisible);
        Assert.False(Find<Button>(window, "NexusTurnOff").IsEffectivelyVisible); // It is off.
        var open = Find<Button>(window, "NexusOpenPage");
        open.Command!.Execute(open.CommandParameter);
        Assert.Equal("https://www.nexusmods.com/dragonage/mods/42", _host.UriLauncher.LastUri?.ToString());
    }

    [AvaloniaFact]
    public async Task NoAnswer_SaysSo_AndTheOldAnswerComesBackWithTheMod()
    {
        Answers("VERIFIED");
        var (window, nexus) = await OpenHairPackAsync();
        await nexus.AgreeCommand.ExecuteAsync(null);
        _reply = _ => Result.Failure<NexusReply>(new Error(DiagnosticCodes.NexusUnreachable, "Couldn't reach Nexus. Try again later."));
        await nexus.CheckCommand.ExecuteAsync(null);
        Settle(window);
        Assert.Equal("Couldn't reach Nexus. Try again later.", Find<TextBlock>(window, "NexusStatus").Text);

        var about = ((MainWindowViewModel)window.DataContext!).Library.About;
        var mod = about.Mod!;
        about.CloseCommand.Execute(null);
        about.OpenCommand.Execute(mod);
        await WaitAsync(window, () => nexus.Answer is not null);

        Assert.Equal(NexusAnswerKind.ScanPassed, nexus.Answer!.Kind);
        Assert.Empty(nexus.StatusMessage);
    }

    [AvaloniaFact]
    public async Task TheKey_IsMasked_AndIsNowhereInWhatIsKept()
    {
        Answers("VERIFIED");
        var (window, nexus) = await OpenHairPackAsync();
        var box = Find<TextBox>(window, "NexusKeyBox");
        box.Text = " made-up-key-123 ";

        await nexus.AgreeCommand.ExecuteAsync(null);

        Assert.NotEqual(default, box.PasswordChar);
        Assert.Equal("made-up-key-123", _host.Resolve<NexusPersonalKey>().Value);
        var folder = Path.GetDirectoryName(_host.PreferencesFile)!;
        var kept = Directory.Exists(folder) ? Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Select(File.ReadAllBytes) : [];
        Assert.All(kept.Concat(_host.FileSystem.AllFiles.Select(f => _host.FileSystem.File.ReadAllBytes(f))), bytes => Assert.Equal(-1, bytes.AsSpan().IndexOf("made-up-key"u8)));
    }

    [AvaloniaFact]
    public async Task Settings_TurnsItOffAgain()
    {
        var (window, nexus) = await OpenHairPackAsync();
        await nexus.AgreeCommand.ExecuteAsync(null);
        ((MainWindowViewModel)window.DataContext!).Library.About.CloseCommand.Execute(null);
        ModsTabScenario.Show<ThisWindowPart>(window);
        Settle(window);
        Screenshots.Save(window, "nexus-settings");
        var off = Find<Button>(window, "NexusOff");
        Assert.True(off.IsEffectivelyVisible);

        await nexus.TurnOffCommand.ExecuteAsync(null);

        Assert.False(nexus.IsAllowed);
    }

    /// <summary>Someone at Nexus trying the test build may not have the game, so there's no profile either.</summary>
    [AvaloniaFact]
    public async Task WithoutTheGame_ADownloadCanStillBeAddedAndChecked()
    {
        Answers("VERIFIED");
        var viewModel = _host.Resolve<MainWindowViewModel>();
        var window = new MainWindow { DataContext = viewModel };
        window.Show();
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        await new ModsTabScenario(_host).ImportHairPackAsync(viewModel);
        var row = viewModel.Library.Mods.Single(m => m.Title == "Hair Pack");
        _size = row.Download!.SizeBytes;
        viewModel.Library.About.OpenCommand.Execute(row);

        await viewModel.ModsTab.ModPage.Nexus!.AgreeCommand.ExecuteAsync(null);
        Settle(window);

        Assert.True(viewModel.Profiles.HasNone);
        Assert.True(Find<Control>(window, "NexusAnswerText").IsEffectivelyVisible);
        Assert.Equal(NexusAnswerKind.ScanPassed, viewModel.ModsTab.ModPage.Nexus.Answer!.Kind);
    }

    [AvaloniaFact]
    public async Task ANormalBuild_ShowsNoneOfIt()
    {
        using var host = new AppTestHost();
        var scenario = new ModsTabScenario(host);
        var (window, viewModel) = await scenario.OpenAsync();
        await scenario.ImportHairPackAsync(viewModel);
        viewModel.Library.About.OpenCommand.Execute(viewModel.Library.Mods.Single(m => m.Title == "Hair Pack"));
        Settle(window);

        Assert.Null(viewModel.ModsTab.ModPage.Nexus);
        Assert.DoesNotContain(window.GetVisualDescendants(), v => v is NexusTestBar or NexusCheckPanel or NexusQuestionSheet or NexusSwitch);
    }

    Task<Result<NexusReply>> INexusFileLookup.FindAsync(string md5, CancellationToken cancellationToken)
    {
        _asked.Add(md5);
        return Task.FromResult(_reply(md5));
    }

    private static T Find<T>(Window window, string name)
        where T : Control
        => window.GetVisualDescendants().OfType<T>().First(c => c.Name == name);

    private static void Settle(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private static async Task WaitAsync(Window window, Func<bool> until)
    {
        for (var i = 0; i < 200 && !until(); i++)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
            Settle(window);
        }

        Assert.True(until());
    }

    private void Answers(string status) => _reply = _ => Result.Success(new NexusReply(
        [new NexusFile("dragonage", 42, "Hair Pack", "1.0", _size, 1) { ScanStatus = status, Category = "MAIN", PageStatus = "published" }]));

    private async Task<(MainWindow Window, NexusCheckViewModel Nexus)> OpenHairPackAsync()
    {
        var scenario = new ModsTabScenario(_host);
        var (window, viewModel) = await scenario.OpenAsync();
        await scenario.ImportHairPackAsync(viewModel);
        var row = viewModel.Library.Mods.Single(m => m.Title == "Hair Pack");
        _size = row.Download!.SizeBytes;
        viewModel.Library.About.OpenCommand.Execute(row);
        Settle(window);
        return (window, viewModel.ModsTab.ModPage.Nexus!);
    }
}
