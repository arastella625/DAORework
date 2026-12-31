using DAORework.Application.Preferences;
using DAORework.Application.Tests.Fakes;
using DAORework.Core.Preferences;
using Xunit;

namespace DAORework.Application.Tests.Preferences;

public sealed class SetBackupsKeptTests
{
    [Fact]
    public async Task TheChoice_IsSaved_AndTheRestIsKept()
    {
        var store = new FakePreferencesStore { Saved = new AppPreferences { Look = "korcari", ModsAsCards = true } };

        var result = await new SetBackupsKept(store).ExecuteAsync(25);

        Assert.True(result.IsSuccess);
        Assert.Equal(25, store.Saved.BackupsKept);
        Assert.Equal("korcari", store.Saved.Look);
        Assert.True(store.Saved.ModsAsCards);
    }

    [Fact]
    public async Task AFileThatCantBeRead_IsLeftAsItIs()
    {
        var store = new FakePreferencesStore { Unreadable = true };

        var result = await new SetBackupsKept(store).ExecuteAsync(25);

        Assert.True(result.IsFailure);
        Assert.Equal(0, store.Saves);
    }
}
