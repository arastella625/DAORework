using DAORework.App.Tests.Fakes;
using DAORework.App.ViewModels;
using DAORework.Application.Preferences;
using DAORework.Application.Saves;
using DAORework.Core.Preferences;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DAORework.App.Tests;

/// <summary><i>Keep the newest</i> on Saves is remembered, and a backup never keeps fewer because it wasn't read yet.</summary>
public sealed class KeepNewestTests : IDisposable
{
    private readonly AppTestHost _host = new();
    private readonly HeldPreferencesStore _store = new();

    public void Dispose() => _host.Dispose();

    [Fact]
    public async Task APick_IsThereAfterARestart()
    {
        var keep = Keep();
        await keep.LoadAsync(TestContext.Current.CancellationToken);
        Assert.Equal(10, keep.Latest);

        keep.Latest = 25;
        await keep.Saving;
        var again = Keep();
        await again.LoadAsync(TestContext.Current.CancellationToken);

        Assert.Equal(25, again.Latest);
    }

    [Theory]
    [InlineData(null, 10)]
    [InlineData(100, 100)]
    [InlineData(50, 100)]
    [InlineData(1000, 100)]
    [InlineData(-1, 5)]
    public async Task ANumberInTheFile_IsOneOfThoseOffered(int? kept, int latest)
    {
        _store.Saved = new AppPreferences { BackupsKept = kept };
        var keep = Keep();

        await keep.LoadAsync(TestContext.Current.CancellationToken);

        Assert.Equal(latest, keep.Latest);
    }

    [Fact]
    public async Task AFileThatCantBeRead_KeepsTheMost()
    {
        _store.IsUnreadable = true;
        var keep = Keep();

        await keep.LoadAsync(TestContext.Current.CancellationToken);

        Assert.Equal(100, keep.Latest);
    }

    [Fact]
    public async Task ABackup_WaitsUntilTheChoiceIsRead()
    {
        var held = new TaskCompletionSource();
        _store.Reading = held.Task;
        var keep = Keep();
        var loading = keep.LoadAsync(TestContext.Current.CancellationToken);

        var backingUp = keep.BackUpAsync("Nobody", TestContext.Current.CancellationToken);
        await Task.Delay(100, TestContext.Current.CancellationToken); // Time for it to end, were it not to wait.
        Assert.False(backingUp.IsCompleted);

        held.SetResult();
        await loading;
        Assert.True((await backingUp).IsFailure); // There is no such profile.
    }

    [Fact]
    public async Task ASaveThatFails_SaysSo()
    {
        var keep = Keep();
        await keep.LoadAsync(TestContext.Current.CancellationToken);
        _store.IsUnreadable = true;

        keep.Latest = 25;
        await keep.Saving;

        Assert.True(keep.IsError);
        Assert.Equal(25, keep.Latest); // It still holds until the window closes.
    }

    private KeepNewestViewModel Keep() =>
        new(_host.Resolve<BackupSaves>(), new GetPreferences(_store), new SetBackupsKept(_store), NullLogger<KeepNewestViewModel>.Instance);
}
