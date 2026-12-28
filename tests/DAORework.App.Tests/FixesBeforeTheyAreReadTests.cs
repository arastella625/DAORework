using System.IO.Abstractions.TestingHelpers;
using Avalonia.Headless.XUnit;
using DAORework.App.ViewModels;
using DAORework.Application.Profiles;
using DAORework.Core.Common;
using Xunit;
using static DAORework.App.Tests.FixesScreenTests;

namespace DAORework.App.Tests;

/// <summary>Until the game folder is read, neither fix is said to be off: the mods come first, and can take minutes (playtest, 2026-12-22).</summary>
public sealed class FixesBeforeTheyAreReadTests : IDisposable
{
    private readonly AppTestHost _host = new();

    public void Dispose() => _host.Dispose();

    [AvaloniaFact]
    public async Task WhileTheModsAreRead_BothFixesSayChecking_NotOff()
    {
        var (window, viewModel) = await OpenFixesTabAsync(_host, FixFixtures.FlaggedExecutable());
        var reading = new TaskCompletionSource();
        viewModel.Library.BeforeWorkAsync = () => reading.Task;

        var selecting = viewModel.SelectProfileAsync("Default", TestContext.Current.CancellationToken);
        window.UpdateLayout();

        Assert.False(selecting.IsCompleted);
        Assert.True(Visible(window, "LaaChecking"));
        Assert.True(Visible(window, "DxvkChecking"));
        Assert.False(Visible(window, "ApplyLaaButton"));
        Assert.False(Visible(window, "LaaSetElsewhere"));
        Assert.False(Visible(window, "InstallDxvkButton"));
        Screenshots.Save(window, "fixes-checking");

        reading.SetResult();
        await selecting;
        window.UpdateLayout();

        Assert.False(Visible(window, "LaaChecking"));
        Assert.False(Visible(window, "DxvkChecking"));
        Assert.True(Visible(window, "LaaSetElsewhere"));
        Assert.True(Visible(window, "InstallDxvkButton"));
    }

    [AvaloniaFact]
    public async Task ReadAgain_APatchThatIsOn_NeverSaysOffMeanwhile()
    {
        var (_, viewModel) = await OpenFixesTabAsync(_host, FixFixtures.Executable());
        await viewModel.Fixes.Change.ApplyLargeAddressAwareCommand.ExecuteAsync(null);
        await viewModel.Fixes.Change.ApplyCommand.ExecuteAsync(null);
        var switches = viewModel.Fixes.Switches;
        Assert.True(switches.LargeAddressAwareOn);
        var said = new List<bool>();
        switches.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(FixSwitchesViewModel.LargeAddressAwareOn))
            {
                said.Add(switches.LargeAddressAwareOn);
            }
        };

        await viewModel.Fixes.Status.RefreshAsync(TestContext.Current.CancellationToken);
        await viewModel.Fixes.Reading;

        Assert.Empty(said);
        Assert.True(switches.LargeAddressAwareOn);
    }

    /// <summary>The first one's fixes showed while the second's mods were read, and a switch there was for the first one's game.</summary>
    [AvaloniaFact]
    public async Task AnotherProfilePicked_WhileTheFirstIsStillRead_NeverShowsTheFirstOnesFixes()
    {
        var token = TestContext.Current.CancellationToken;
        var (window, viewModel) = await OpenFixesTabAsync(_host, FixFixtures.FlaggedExecutable());
        await SeedSecondAsync();
        var (first, second) = (new TaskCompletionSource(), new TaskCompletionSource());
        var holds = new Queue<Task>([first.Task, second.Task]);
        viewModel.Library.BeforeWorkAsync = () => holds.TryDequeue(out var held) ? held : Task.CompletedTask;

        var older = viewModel.SelectProfileAsync("Default", token);
        var newer = viewModel.SelectProfileAsync("Second", token);
        first.SetResult();
        await older;
        window.UpdateLayout();

        Assert.False(newer.IsCompleted);
        Assert.True(Visible(window, "LaaChecking"));
        Assert.False(Visible(window, "LaaSetElsewhere"));

        second.SetResult();
        await newer;
        window.UpdateLayout();

        Assert.Equal("Second", viewModel.Fixes.Change.ProfileName);
        Assert.True(Visible(window, "ApplyLaaButton"));
    }

    /// <summary>The cards were the second one's, and a switch there patched the first one's game.</summary>
    [AvaloniaFact]
    public async Task AnotherProfilePicked_WhileTheFirstOnesSavesAreRead_KeepsTheFixesOnTheSecond()
    {
        var token = TestContext.Current.CancellationToken;
        var (window, viewModel) = await OpenFixesTabAsync(_host, FixFixtures.FlaggedExecutable());
        await SeedSecondAsync();
        var saves = new TaskCompletionSource();
        var holds = new Queue<Task>([saves.Task]);
        viewModel.Saves.BeforeWorkAsync = () => holds.TryDequeue(out var held) ? held : Task.CompletedTask;
        var onlySavesLeft = false;
        viewModel.Profile.Paths.PropertyChanged += (_, e) => onlySavesLeft |= e.PropertyName == nameof(PageViewModel.IsBusy) && !viewModel.Profile.Paths.IsBusy;

        var older = viewModel.SelectProfileAsync("Default", token);
        await HomeScenario.UntilAsync(() => onlySavesLeft);
        await viewModel.SelectProfileAsync("Second", token);
        saves.SetResult();
        await older;
        window.UpdateLayout();

        Assert.Equal("Second", viewModel.Fixes.Change.ProfileName);
        Assert.Equal("Second", viewModel.Fixes.Status.ProfileName);
        Assert.True(Visible(window, "ApplyLaaButton"));
    }

    [AvaloniaFact]
    public async Task ALateReadOfTheProfileLeft_DoesNotShowOnTheCards()
    {
        var (_, viewModel) = await OpenFixesTabAsync(_host, FixFixtures.FlaggedExecutable());
        var switches = viewModel.Fixes.Switches;

        switches.Forget("Second");
        await viewModel.Fixes.Status.RefreshAsync(TestContext.Current.CancellationToken); // Still Default's.
        await viewModel.Fixes.Reading;

        Assert.False(switches.IsKnown);
    }

    [AvaloniaFact]
    public async Task WithNoProfile_NothingIsBeingChecked()
    {
        var (window, viewModel) = await OpenFixesTabAsync(_host, FixFixtures.Executable());

        await viewModel.SelectProfileAsync(null, TestContext.Current.CancellationToken);
        window.UpdateLayout();

        Assert.False(Visible(window, "LaaChecking"));
        Assert.False(Visible(window, "DxvkChecking"));
    }

    // Its game's program has no 4 GB flag, and Default's has.
    private async Task SeedSecondAsync()
    {
        var install = MockUnixSupport.Path(@"E:\Other\Dragon Age");
        var program = GamePaths.GameExecutable(install);
        _host.FileSystem.AddFile(program, new MockFileData(FixFixtures.Executable()));
        var profiles = _host.Resolve<IProfileRepository>();
        var first = await profiles.LoadAsync("Default", TestContext.Current.CancellationToken);
        await profiles.SaveAsync(first! with { Name = "Second", InstallDirectory = install, GameExecutablePath = program }, TestContext.Current.CancellationToken);
    }
}
