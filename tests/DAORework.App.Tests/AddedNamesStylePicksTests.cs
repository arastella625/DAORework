using DAORework.App.Tests.Fakes;
using DAORework.App.ViewModels;
using DAORework.Application.Preferences;
using DAORework.Core.Preferences;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>Reading and picking how the names of what a mod adds show (ADR-0069 §2), when the file is slow.</summary>
public sealed class AddedNamesStylePicksTests
{
    private readonly HeldPreferencesStore _store = new();

    [Fact]
    public async Task AChoiceRead_Shows_AndIsNotSavedAgain()
    {
        _store.Saved = new AppPreferences { NamesAsWritten = true };
        var names = Names();

        await names.LoadAsync(TestContext.Current.CancellationToken);
        await names.Saving;

        Assert.True(names.AsWritten);
        Assert.Equal(0, _store.Saves);
    }

    [Fact]
    public async Task APickMadeWhileTheFileIsRead_Stands_AndIsSaved()
    {
        var held = new TaskCompletionSource();
        _store.Reading = held.Task;
        var names = Names();
        var loading = names.LoadAsync(TestContext.Current.CancellationToken);
        await _store.ReadBegan;

        names.AsWritten = true;
        held.SetResult();
        await loading;
        await names.Saving;

        Assert.True(names.AsWritten);
        Assert.True(_store.Saved.NamesAsWritten);
    }

    [Fact]
    public async Task QuickPicks_AreSavedOneAfterAnother_AndTheLastIsKept()
    {
        var names = Names();
        await names.LoadAsync(TestContext.Current.CancellationToken);
        var held = new TaskCompletionSource();
        _store.Saving = held.Task;

        names.AsWritten = true;
        names.AsWritten = false;
        await Task.Delay(100, TestContext.Current.CancellationToken); // Time for the second to begin, were it not to wait.
        Assert.InRange(_store.Saves, 0, 1);

        held.SetResult();
        await names.Saving;
        Assert.Equal(2, _store.Saves);
        Assert.False(_store.Saved.NamesAsWritten);
    }

    private AddedNamesStyleViewModel Names() =>
        new(new GetPreferences(_store), new SetNamesAsWritten(_store), NullLogger<AddedNamesStyleViewModel>.Instance);
}
