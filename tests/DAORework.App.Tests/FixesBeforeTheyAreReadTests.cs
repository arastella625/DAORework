using Avalonia.Headless.XUnit;
using DAORework.App.ViewModels;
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

    [AvaloniaFact]
    public async Task WithNoProfile_NothingIsBeingChecked()
    {
        var (window, viewModel) = await OpenFixesTabAsync(_host, FixFixtures.Executable());

        await viewModel.SelectProfileAsync(null, TestContext.Current.CancellationToken);
        window.UpdateLayout();

        Assert.False(Visible(window, "LaaChecking"));
        Assert.False(Visible(window, "DxvkChecking"));
    }
}
