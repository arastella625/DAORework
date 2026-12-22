using DAORework.Application.Preferences;
using DAORework.Application.Tests.Fakes;
using DAORework.Core.Preferences;
using Xunit;

namespace DAORework.Application.Tests.Preferences;

/// <summary>Showing the names of what a mod adds as its files write them (ADR-0069 §2).</summary>
public sealed class SetNamesAsWrittenTests
{
    [Fact]
    public async Task AsWritten_IsSaved_AndTheRestIsKept()
    {
        var store = new FakePreferencesStore { Saved = new AppPreferences { Look = "korcari", ModsAsCards = true, Motion = MotionChoice.Off } };

        var result = await new SetNamesAsWritten(store).ExecuteAsync(asWritten: true);

        Assert.True(result.IsSuccess);
        Assert.True(store.Saved.NamesAsWritten);
        Assert.Equal(("korcari", true, MotionChoice.Off), (store.Saved.Look, store.Saved.ModsAsCards, store.Saved.Motion));
    }

    [Fact]
    public async Task TidiedAgain_IsSaved()
    {
        var store = new FakePreferencesStore { Saved = new AppPreferences { NamesAsWritten = true } };

        await new SetNamesAsWritten(store).ExecuteAsync(asWritten: false);

        Assert.False(store.Saved.NamesAsWritten);
    }

    [Fact]
    public async Task AFileThatCantBeRead_IsLeftAsItIs()
    {
        var store = new FakePreferencesStore { Unreadable = true };

        var result = await new SetNamesAsWritten(store).ExecuteAsync(asWritten: true);

        Assert.True(result.IsFailure);
        Assert.Equal(0, store.Saves);
    }
}
