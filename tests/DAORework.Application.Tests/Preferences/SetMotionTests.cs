using DAORework.Application.Preferences;
using DAORework.Application.Tests.Fakes;
using DAORework.Core.Preferences;
using Xunit;

namespace DAORework.Application.Tests.Preferences;

public sealed class SetMotionTests
{
    [Fact]
    public async Task TheChoice_IsSaved_AndTheRestIsKept()
    {
        var store = new FakePreferencesStore { Saved = new AppPreferences { Look = "korcari", ModsAsCards = true } };

        var result = await new SetMotion(store).ExecuteAsync(MotionChoice.Off);

        Assert.True(result.IsSuccess);
        Assert.Equal(MotionChoice.Off, store.Saved.Motion);
        Assert.Equal("korcari", store.Saved.Look);
        Assert.True(store.Saved.ModsAsCards);
    }

    [Fact]
    public async Task AFileThatCantBeRead_IsLeftAsItIs()
    {
        var store = new FakePreferencesStore { Unreadable = true };

        var result = await new SetMotion(store).ExecuteAsync(MotionChoice.On);

        Assert.True(result.IsFailure);
        Assert.Equal(0, store.Saves);
    }
}
