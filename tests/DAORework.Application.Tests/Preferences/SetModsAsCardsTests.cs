using DAORework.Application.Preferences;
using DAORework.Application.Tests.Fakes;
using DAORework.Core.Preferences;
using Xunit;

namespace DAORework.Application.Tests.Preferences;

public sealed class SetModsAsCardsTests
{
    [Fact]
    public async Task Cards_AreSaved_AndTheRestIsKept()
    {
        var store = new FakePreferencesStore { Saved = new AppPreferences { Look = "korcari", GuideClosed = true } };

        var result = await new SetModsAsCards(store).ExecuteAsync(asCards: true);

        Assert.True(result.IsSuccess);
        Assert.True(store.Saved.ModsAsCards);
        Assert.Equal("korcari", store.Saved.Look);
        Assert.True(store.Saved.GuideClosed);
    }

    [Fact]
    public async Task AFileThatCantBeRead_IsLeftAsItIs()
    {
        var store = new FakePreferencesStore { Unreadable = true };

        var result = await new SetModsAsCards(store).ExecuteAsync(asCards: true);

        Assert.True(result.IsFailure);
        Assert.Equal(0, store.Saves); // A file held for a moment keeps the look and the guide's state.
    }
}
