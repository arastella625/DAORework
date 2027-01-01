using DAORework.Application.Headers;
using DAORework.Application.Preferences;
using DAORework.Application.Tests.Fakes;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Headers;
using DAORework.Core.Preferences;
using Xunit;

namespace DAORework.Application.Tests.Headers;

/// <summary>Choosing, trying, saving and loading a header of the player's own (ADR-0065 §1, §2 and §7).</summary>
public sealed class HeaderUseCasesTests
{
    private static readonly HeaderStarter _starter = new(new byte[] { 1, 2, 3 }, "sleeping-ridge.aseprite");
    private static readonly Error _tooLarge = new(DiagnosticCodes.HeaderPictureTooLarge, "Too large.");

    private readonly FakePreferencesStore _preferences = new() { Saved = new AppPreferences { Look = "korcari" } };
    private readonly FakeHeaderPictureStore _pictures = new();

    [Fact]
    public async Task Choose_KeepsThePicture_AndShowsIt_RememberingItsName()
    {
        var source = Path.Combine("drawings", "boat.gif");

        var chosen = await new ChooseHeader(_preferences, _pictures).ExecuteAsync(source);

        Assert.Equal([source], _pictures.Kept);
        Assert.Equal(new OwnHeader(_pictures.Next.Value, "boat.gif"), chosen.Value);
        Assert.Equal((HeaderChoice.Own, "boat.gif", "korcari"), (_preferences.Saved.Header, _preferences.Saved.HeaderName, _preferences.Saved.Look));
    }

    [Fact]
    public async Task Starter_IsKeptAndShown_AsAChosenOneIs()
    {
        var used = await new UseHeaderStarter(_preferences, _pictures).ExecuteAsync(_starter);

        Assert.Equal([_starter.Picture], _pictures.Kept);
        Assert.Equal(_starter.Name, used.Value.Name);
        Assert.Equal((HeaderChoice.Own, _starter.Name), (_preferences.Saved.Header, _preferences.Saved.HeaderName));
    }

    [Fact]
    public async Task APictureThatCantBeUsed_ChangesNothing()
    {
        _pictures.Next = Result.Failure<HeaderPicture>(_tooLarge);

        var chosen = await new ChooseHeader(_preferences, _pictures).ExecuteAsync("huge.gif");
        var used = await new UseHeaderStarter(_preferences, _pictures).ExecuteAsync(_starter);

        Assert.Equal((_tooLarge, _tooLarge), (chosen.Error, used.Error));
        Assert.Equal(0, _preferences.Saves);
    }

    [Fact]
    public async Task PreferencesThatCantBeRead_KeepNoPicture_AndAreLeftAlone()
    {
        _preferences.Unreadable = true;

        Assert.True((await new ChooseHeader(_preferences, _pictures).ExecuteAsync("boat.gif")).IsFailure);
        Assert.True((await new UseHeaderStarter(_preferences, _pictures).ExecuteAsync(_starter)).IsFailure);
        Assert.True((await new SetHeader(_preferences).ExecuteAsync(HeaderChoice.Nothing, HeaderColours.Look)).IsFailure);
        Assert.True((await new LoadHeader(_preferences, _pictures).ExecuteAsync()).IsFailure);

        Assert.Empty(_pictures.Kept);
        Assert.Equal(0, _preferences.Saves);
    }

    [Fact]
    public async Task Load_IsNothing_UntilOneIsChosen_ThenItsPicture_OrWhyNot()
    {
        var load = new LoadHeader(_preferences, _pictures);
        Assert.Null((await load.ExecuteAsync()).Value);

        _preferences.Saved = _preferences.Saved with { HeaderName = "boat.gif" };
        Assert.Equal("boat.gif", (await load.ExecuteAsync()).Value!.Name);

        _pictures.Next = Result.Failure<HeaderPicture>(_tooLarge);
        Assert.Equal(_tooLarge, (await load.ExecuteAsync()).Error);
    }

    [Fact]
    public async Task SetHeader_SavesBothPicks_AndKeepsThePicturesName()
    {
        _preferences.Saved = _preferences.Saved with { HeaderName = "boat.gif" };

        var set = await new SetHeader(_preferences).ExecuteAsync(HeaderChoice.Look, HeaderColours.Look);

        Assert.Same(_preferences.Saved, set.Value);
        Assert.Equal((HeaderChoice.Look, HeaderColours.Look, "boat.gif"), (set.Value.Header, set.Value.HeaderColours, set.Value.HeaderName));
    }

    [Fact]
    public async Task SaveStarter_WritesItWhereAsked()
    {
        Assert.True((await new SaveHeaderStarter(_pictures).ExecuteAsync(_starter, "mine.aseprite")).IsSuccess);

        Assert.Equal([(_starter.Picture, "mine.aseprite")], _pictures.Kept);
    }
}
