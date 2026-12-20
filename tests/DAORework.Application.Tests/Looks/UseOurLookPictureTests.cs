using DAORework.Application.Abstractions;
using DAORework.Application.Looks;
using DAORework.Application.Tests.Fakes;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Looks;
using Xunit;

namespace DAORework.Application.Tests.Looks;

/// <summary><i>Try ours</i> (M7): our picture behind a look, copied in as a picked one is.</summary>
public sealed class UseOurLookPictureTests
{
    private static readonly byte[] _ours = [0x89, 0x50, 0x4E, 0x47];

    private readonly FakeLookStore _looks = new();
    private readonly FakeBackgroundImageImporter _importer = new();

    public UseOurLookPictureTests() => _looks.Looks["look-a"] = new Look { Id = "look-a", Name = "Wilds run", BaseTheme = "korcari" };

    [Fact]
    public async Task Execute_CopiesOurPictureIn_AtTheDefaults_AndKeepsTheLook()
    {
        var used = await new UseOurLookPicture(_looks, _importer).ExecuteAsync(new UseOurLookPictureRequest("look-a", _ours));

        Assert.Same(_ours, _importer.Given);
        var background = used.Value.Background!;
        Assert.Equal(("background.png", "#D8C9A0"), (background.FileName, background.Brightest));
        Assert.Equal((BackgroundFit.Fill, 40, 80, 6), (background.Fit, background.Tint, background.Dim, background.Blur));
        Assert.Same(used.Value, _looks.Looks["look-a"]);
    }

    [Fact]
    public async Task Execute_OverAPictureOfYours_KeepsHowItsBlended()
    {
        _looks.Looks["look-a"] = _looks.Looks["look-a"] with { Background = new LookBackground { FileName = "background.png", Brightest = "#FFFFFF", Tint = 70, Dim = 90, Blur = 12 } };

        var used = await new UseOurLookPicture(_looks, _importer).ExecuteAsync(new UseOurLookPictureRequest("look-a", _ours));

        Assert.Equal((70, 90, 12), (used.Value.Background!.Tint, used.Value.Background.Dim, used.Value.Background.Blur));
    }

    [Fact]
    public async Task Execute_WhenItCantBeCopied_LeavesTheLookAsItWas()
    {
        _importer.Next = Result.Failure<ImportedPicture>(new Error(DiagnosticCodes.LookImageUnreadable, "Unreadable."));

        var used = await new UseOurLookPicture(_looks, _importer).ExecuteAsync(new UseOurLookPictureRequest("look-a", _ours));

        Assert.Equal(DiagnosticCodes.LookImageUnreadable, used.Error!.Code);
        Assert.Null(_looks.Looks["look-a"].Background);
    }

    [Fact]
    public async Task Execute_ForALookThatsGone_SaysSo_WithoutCopyingAnything()
    {
        var used = await new UseOurLookPicture(_looks, _importer).ExecuteAsync(new UseOurLookPictureRequest("look-gone", _ours));

        Assert.Equal(DiagnosticCodes.LookNotFound, used.Error!.Code);
        Assert.Null(_importer.Given);
    }
}
