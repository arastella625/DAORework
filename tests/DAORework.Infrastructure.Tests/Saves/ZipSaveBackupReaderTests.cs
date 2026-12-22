using System.IO.Abstractions.TestingHelpers;
using System.IO.Compression;
using DAORework.Application.Abstractions;
using DAORework.Core.Diagnostics;
using Xunit;
using static DAORework.Infrastructure.Tests.Saves.PutBackRig;

namespace DAORework.Infrastructure.Tests.Saves;

/// <summary>Any zip can be dropped into the folder of backups, so a bad one is refused whole, before a save is touched (ADR-0068 §1).</summary>
public sealed class ZipSaveBackupReaderTests : IDisposable
{
    private const string Manifest = "manifest.json";
    private const string Schema1 = """{ "schemaVersion": 1, "profileName": "Someone", "files": [] }""";
    private const string Good = "Characters/" + Slot1;

    private readonly PutBackRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task ABackupMadeBeforePutBacks_IsStillPutBack()
    {
        var name = _rig.DropZip((Manifest, Schema1), (Good, "old"));

        Assert.True((await _rig.PutBackAsync(name)).IsSuccess);

        Assert.Equal("old", _rig.Saves[Slot1]);
    }

    [Theory]
    [InlineData("Characters/../../Settings/AddIns.xml", "x")]
    [InlineData("Characters/Lyra/x.das:hidden", "x")]
    [InlineData("Characters/Lyra/", "")]
    [InlineData("Settings/KeyBindings.ini", "x")]
    [InlineData("Characters/Lyra/helper.exe", "x")]
    [InlineData("Characters/Lyra/Saves/Slot_1/renamed.das", "MZ and the rest")]
    [InlineData("Characters/lyra/saves/slot_1/slot_1.das", "x")]
    public async Task OneUnsafeEntry_RefusesTheWholeBackup_AndWritesNothing(string entry, string content)
    {
        _rig.Play((Quick, "mine"));
        var files = _rig.FileSystem.AllFiles.ToList();
        var name = _rig.DropZip((Manifest, Schema1), (Good, "old"), (entry, content));

        var refused = await _rig.PutBackAsync(name);

        Assert.Equal(DiagnosticCodes.SaveBackupUnsafeEntry, refused.Error?.Code);
        Assert.Contains("Nothing was changed.", refused.Error!.Message, StringComparison.Ordinal); // A failure has an error.
        Assert.Equal(files.Append(Path.Combine(_rig.BackupsFolder, name)).Order(), _rig.FileSystem.AllFiles.Order());
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("""{ "schemaVersion": 99 }""")]
    [InlineData("""{ "schemaVersion": "two" }""")]
    [InlineData("""{ "schemaVersion": 2, "created": [], "created": [] }""")]
    [InlineData("""{ "schemaVersion": 2, "created": 5 }""")]
    public async Task AManifestThatCantBeRead_IsAPlainFailure(string manifest)
    {
        Assert.Equal(DiagnosticCodes.SavePutBackFailed, (await _rig.PlanAsync(_rig.DropZip((Manifest, manifest), (Good, "old")))).Error?.Code);
    }

    [Fact]
    public async Task AManifestThatSaysNullForItsLists_IsReadAsEmpty()
    {
        var name = _rig.DropZip((Manifest, """{ "schemaVersion": 2, "putBackFrom": null, "created": null }"""), (Good, "old"));

        using var opened = (await _rig.Get<ISaveBackupReader>().OpenAsync(Profile, name)).Value;

        Assert.Empty(opened.Manifest.Created);
        Assert.Null(opened.Manifest.PutBackFrom);
    }

    [Fact]
    public async Task ADamagedZip_IsAPlainFailure()
    {
        Assert.Equal(DiagnosticCodes.SavePutBackFailed, (await _rig.PlanAsync(_rig.DropFile("not a zip"u8.ToArray()))).Error?.Code);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public async Task AFileThatIsntAsLongAsTheZipSays_IsRefused(int off)
    {
        var name = _rig.DropZip((Manifest, Schema1), (Good, new string('s', 5000)));
        var path = Path.Combine(_rig.BackupsFolder, name);
        _rig.FileSystem.File.WriteAllBytes(path, SayAnotherSize(_rig.FileSystem.File.ReadAllBytes(path), 5000, 5000 + off));

        Assert.Equal(DiagnosticCodes.SavePutBackFailed, (await _rig.PlanAsync(name)).Error?.Code);
        Assert.Empty(_rig.Saves);
    }

    [Fact]
    public async Task ASaveWithABadByte_IsRefused_AndNamedInTheCause()
    {
        var name = _rig.DropZip((Manifest, Schema1), (Good, "abcdefgh"));
        var path = Path.Combine(_rig.BackupsFolder, name);
        var zip = _rig.FileSystem.File.ReadAllBytes(path);
        using (var read = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read))
        {
            var checksum = BitConverter.GetBytes(read.GetEntry(Good)!.Crc32); // DropZip put it in.
            zip[zip.AsSpan().LastIndexOf(checksum)] ^= 1; // As if the save's own bytes were what changed.
        }

        _rig.FileSystem.File.WriteAllBytes(path, zip);

        var damaged = await _rig.PlanAsync(name);

        Assert.Equal(DiagnosticCodes.SavePutBackFailed, damaged.Error?.Code);
        Assert.Contains(Slot1, damaged.Error?.Cause, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("20260801-120000-000-gone.zip")]
    [InlineData("../Other/20260801-120000-000-abcd.zip")]
    [InlineData(@"..\Other\20260801-120000-000-abcd.zip")]
    [InlineData("20260801-120000-000-in/a.zip")]
    [InlineData("notes.zip")]
    [InlineData("")]
    public async Task AName_ThatIsntAPlainBackupInThisProfilesFolder_IsNotFound(string name)
    {
        _rig.FileSystem.AddFile(Path.Combine(_rig.BackupsFolder, "..", "Other", "20260801-120000-000-abcd.zip"), new MockFileData(Array.Empty<byte>()));
        _rig.FileSystem.AddFile(Path.Combine(_rig.BackupsFolder, "20260801-120000-000-in", "a.zip"), new MockFileData(Array.Empty<byte>()));
        _rig.FileSystem.AddFile(Path.Combine(_rig.BackupsFolder, "notes.zip"), new MockFileData(Array.Empty<byte>()));

        var missing = await _rig.PlanAsync(name);

        Assert.Equal(DiagnosticCodes.SavePutBackFailed, missing.Error?.Code);
        Assert.Equal("There's no backup of that name.", missing.Error!.Message); // A failure has an error.
    }

    // The size a zip declares, in its list at the end, which is the one read first.
    private static byte[] SayAnotherSize(byte[] zip, int size, int said)
    {
        var (from, to) = (BitConverter.GetBytes(size), BitConverter.GetBytes(said));
        var at = zip.AsSpan().LastIndexOf(from);
        to.CopyTo(zip, at);
        using var check = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read);
        Assert.Equal(said, check.GetEntry(Good)!.Length); // DropZip put it in.
        return zip;
    }
}
