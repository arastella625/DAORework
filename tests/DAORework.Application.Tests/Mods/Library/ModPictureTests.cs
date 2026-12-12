using DAORework.Application.Abstractions;
using DAORework.Application.Mods.Library;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Library;
using Xunit;

namespace DAORework.Application.Tests.Mods.Library;

/// <summary><i>Add a picture</i> and picking the lead one (P2.10-04, ADR-0049 §4).</summary>
public sealed class ModPictureTests
{
    private readonly FakePictures _pictures = new();
    private readonly FakeImporter _importer = new();

    [Fact]
    public async Task AnAddedPicture_LeadsTheModsOwn()
    {
        var result = await new AddModPicture(_importer, _pictures).ExecuteAsync("hair", "mine.png");

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(["pictures/abc.png", "shots/front.png", "shots/side.png"], _pictures.Saved);
        Assert.Equal(("hair", "mine.png"), _importer.Imported);
    }

    [Fact]
    public async Task APictureThatWontDo_SavesNothing()
    {
        _importer.Next = Result.Failure<string>(new Error(DiagnosticCodes.ModPictureUnreadable, "That picture couldn't be added."));

        var result = await new AddModPicture(_importer, _pictures).ExecuteAsync("hair", "notes.png");

        Assert.Equal(DiagnosticCodes.ModPictureUnreadable, result.Error!.Code);
        Assert.Null(_pictures.Saved);
    }

    [Fact]
    public async Task AModThatHasGone_SavesNothing()
    {
        _pictures.Entry = null;

        var result = await new AddModPicture(_importer, _pictures).ExecuteAsync("hair", "mine.png");

        Assert.Equal(DiagnosticCodes.ModNotInLibrary, result.Error!.Code);
        Assert.Null(_pictures.Saved);
    }

    [Fact]
    public async Task APickMadeWhileAPictureIsAdded_IsKept()
    {
        var add = new AddModPicture(_importer, _pictures);
        _importer.Meanwhile = () => _pictures.Entry = _pictures.Entry! with { Pictures = ["shots/side.png", "shots/front.png"] };

        await add.ExecuteAsync("hair", "mine.png");

        Assert.Equal(["pictures/abc.png", "shots/side.png", "shots/front.png"], _pictures.Saved);
    }

    [Fact]
    public async Task APickedPicture_Leads()
    {
        var result = await new ChooseLeadPicture(_pictures).ExecuteAsync("hair", "shots/side.png");

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(["shots/side.png", "shots/front.png"], _pictures.Saved);
    }

    [Fact]
    public async Task ThePictureAlreadyLeading_SavesNothing()
    {
        var result = await new ChooseLeadPicture(_pictures).ExecuteAsync("hair", "shots/front.png");

        Assert.True(result.IsSuccess);
        Assert.Null(_pictures.Saved);
    }

    [Fact]
    public async Task APictureTheModDoesntHave_IsRefused()
    {
        var result = await new ChooseLeadPicture(_pictures).ExecuteAsync("hair", "shots/gone.png");

        Assert.Equal(DiagnosticCodes.ModPictureUnreadable, result.Error!.Code);
        Assert.Null(_pictures.Saved);
    }

    private sealed class FakeImporter : IModPictureImporter
    {
        public Result<string> Next { get; set; } = Result.Success("pictures/abc.png");

        public (string ModId, string Source)? Imported { get; private set; }

        /// <summary>Gets or sets what happens while the picture is decoded, such as the player picking another lead.</summary>
        public Action? Meanwhile { get; set; }

        public Task<Result<string>> ImportAsync(string modId, string sourcePath, CancellationToken cancellationToken = default)
        {
            Imported = (modId, sourcePath);
            Meanwhile?.Invoke();
            return Task.FromResult(Next);
        }
    }

    private sealed class FakePictures : ILibraryPictures
    {
        public LibraryEntry? Entry { get; set; } = new LibraryEntry(new LibraryMod("hair", "Hair", ModKind.Override, []), "hair.zip", "sha", DateTimeOffset.UnixEpoch)
        {
            Pictures = ["shots/front.png", "shots/side.png"],
        };

        public IReadOnlyList<string>? Saved { get; private set; }

        public Task<Result<LibraryEntry>> ChangeAsync(string modId, Func<IReadOnlyList<string>, IReadOnlyList<string>?> reorder, CancellationToken cancellationToken = default)
        {
            if (Entry is null)
            {
                return Task.FromResult(Result.Failure<LibraryEntry>(new Error(DiagnosticCodes.ModNotInLibrary, "Gone.")));
            }

            var pictures = Entry.Pictures ?? [];
            if (reorder(pictures) is not { } changed || changed.SequenceEqual(pictures))
            {
                return Task.FromResult(Result.Success(Entry));
            }

            Saved = changed;
            return Task.FromResult(Result.Success(Entry with { Pictures = changed }));
        }
    }
}
