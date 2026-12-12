using System.IO.Abstractions.TestingHelpers;
using System.IO.Compression;
using DAORework.Application.Common;
using DAORework.Application.Mods.Library;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Library;
using DAORework.Infrastructure.Mods;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using SkiaSharp;
using Xunit;

namespace DAORework.Infrastructure.Tests.Mods;

/// <summary>
/// <i>Add a picture</i> and picking the lead one against the Library (P2.10-04, ADR-0049 §4, §6): the copy goes under
/// <c>pictures/</c>, the mod's own files never change, and its <c>mod.json</c> changes only its list of pictures.
/// </summary>
public sealed class ModPictureStoreTests
{
    private static readonly string _appData = MockUnixSupport.Path(@"C:\AppData\DAORework");
    private static readonly string _download = MockUnixSupport.Path(@"C:\Users\Me\Downloads\Ashen Braids.zip");
    private static readonly string _mine = MockUnixSupport.Path(@"C:\Users\Me\Pictures\my braids.jpg");

    private readonly MockFileSystem _fileSystem = new();
    private readonly FolderModLibrary _library;
    private readonly LibraryPictures _pictures;
    private readonly SkiaModPictureImporter _importer;

    public ModPictureStoreTests()
    {
        var options = Options.Create(new DaoReworkOptions { AppDataDirectory = _appData });
        _library = new FolderModLibrary(_fileSystem, options, new FakeTimeProvider());
        _pictures = new LibraryPictures(_fileSystem, options, new FakeTimeProvider());
        _importer = new SkiaModPictureImporter(_fileSystem, options);
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in new[] { ("braids.mmh", "model"u8.ToArray()), ("readme.txt", "Four braids."u8.ToArray()), ("shots/front.png", Draw(800, 600)), ("shots/side.png", Draw(800, 600)) })
            {
                using var stream = zip.CreateEntry(name).Open();
                stream.Write(content);
            }
        }

        _fileSystem.AddFile(_download, new MockFileData(buffer.ToArray()));
    }

    [Fact]
    public async Task AddedPicture_IsAScaledCopyUnderPictures_AndLeads()
    {
        var mod = await ImportAsync();
        var original = Draw(4000, 2000, SKEncodedImageFormat.Jpeg);
        _fileSystem.AddFile(_mine, new MockFileData(original));

        var result = await new AddModPicture(_importer, _pictures).ExecuteAsync(mod.Mod.Id, _mine);

        Assert.True(result.IsSuccess, result.Error?.Message);
        var listed = Assert.Single(await _library.ListAsync());
        var added = listed.Pictures![0];
        Assert.StartsWith(PictureOrder.Folder, added, StringComparison.Ordinal);
        Assert.Equal(["shots/front.png", "shots/side.png"], listed.Pictures.Skip(1));
        using var copy = SKBitmap.Decode(_fileSystem.File.ReadAllBytes(Path.Combine(_appData, "library", mod.Mod.Id, added)));
        Assert.Equal((SkiaModPictureImporter.MaxEdge, SkiaModPictureImporter.MaxEdge / 2), (copy.Width, copy.Height));
        Assert.Equal(mod.Mod.Files, listed.Mod.Files); // The copy never reaches the game.
        Assert.Equal("Four braids.", listed.Description);
        Assert.Equal(original, _fileSystem.File.ReadAllBytes(_mine));
    }

    [Fact]
    public async Task TheSamePictureAddedTwice_IsKeptOnce()
    {
        var mod = await ImportAsync();
        _fileSystem.AddFile(_mine, new MockFileData(Draw(300, 200)));
        var add = new AddModPicture(_importer, _pictures);

        await add.ExecuteAsync(mod.Mod.Id, _mine);
        var again = await add.ExecuteAsync(mod.Mod.Id, _mine);

        Assert.Equal(3, again.Value.Pictures!.Count);
        Assert.Single(_fileSystem.Directory.GetFiles(Path.Combine(_appData, "library", mod.Mod.Id, "pictures")));
    }

    [Fact]
    public async Task AFileThatIsNotAPicture_ChangesNothing_AndIsNotNamed()
    {
        var mod = await ImportAsync();
        _fileSystem.AddFile(_mine, new MockFileData("MZ a program with a picture's name"));

        var result = await new AddModPicture(_importer, _pictures).ExecuteAsync(mod.Mod.Id, _mine);

        Assert.Equal(DiagnosticCodes.ModPictureUnreadable, result.Error!.Code);
        Assert.DoesNotContain("braids", result.Error.Message, StringComparison.OrdinalIgnoreCase); // No paths in what may be logged.
        Assert.False(_fileSystem.Directory.Exists(Path.Combine(_appData, "library", mod.Mod.Id, "pictures")));
        Assert.Equal(["shots/front.png", "shots/side.png"], Assert.Single(await _library.ListAsync()).Pictures);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("../library")]
    public async Task AModNotInTheLibrary_GetsNoCopy(string modId)
    {
        await ImportAsync();
        _fileSystem.AddFile(_mine, new MockFileData(Draw(300, 200)));

        var result = await new AddModPicture(_importer, _pictures).ExecuteAsync(modId, _mine);

        Assert.Equal(DiagnosticCodes.ModNotInLibrary, result.Error!.Code);
    }

    [Fact]
    public async Task APickedPicture_Leads_AndTheRestOfModJsonStays()
    {
        var mod = await ImportAsync();

        var result = await new ChooseLeadPicture(_pictures).ExecuteAsync(mod.Mod.Id, "shots/side.png");

        Assert.True(result.IsSuccess, result.Error?.Message);
        var listed = Assert.Single(await _library.ListAsync());
        Assert.Equal(["shots/side.png", "shots/front.png"], listed.Pictures);
        Assert.Equal((mod.Description, mod.SourceSha256, mod.Scan), (listed.Description, listed.SourceSha256, listed.Scan));
        Assert.Equal(mod.Mod.Files, listed.Mod.Files);
    }

    private async Task<LibraryEntry> ImportAsync() => (await _library.ImportAsync(_download, CancellationToken.None)).Value.Entry;

    private static byte[] Draw(int width, int height, SKEncodedImageFormat format = SKEncodedImageFormat.Png)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.SlateGray);
        using var data = bitmap.Encode(format, 90);
        return data.ToArray();
    }
}
