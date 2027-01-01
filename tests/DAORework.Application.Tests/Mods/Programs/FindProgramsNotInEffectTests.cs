using System.Security.Cryptography;
using System.Text;
using DAORework.Application.Abstractions;
using DAORework.Application.Mods.Programs;
using DAORework.Application.Tests.Fakes;
using DAORework.Core.Common;
using DAORework.Core.Fixes;
using DAORework.Core.Mods.Library;
using DAORework.Core.Mods.Planning;
using Xunit;

namespace DAORework.Application.Tests.Mods.Programs;

/// <summary>P2.8-09 (ADR-0033 §4): a mod that runs inside the game counts as on while its program files match the record.</summary>
public sealed class FindProgramsNotInEffectTests
{
    private const string Install = "D:/Games/Dragon Age";
    private const string DaoLib = "dao-lib-11223344";

    private static readonly byte[] _dll = Encoding.ASCII.GetBytes("MZ dinput8");
    private static readonly byte[] _ini = Encoding.ASCII.GetBytes("[DAOLib]\nlog=0");

    private readonly InMemoryDeploymentStores _stores = new();
    private readonly FakeInstallFiles _files = new();
    private readonly Library _library = new();

    [Fact]
    public async Task EverythingAsPlaced_NamesNothing()
    {
        await PlaceDaoLib();

        Assert.Empty(await Find());
    }

    [Fact]
    public async Task AnEditedIni_DoesNotCount()
    {
        await PlaceDaoLib();
        _files.Files["bin_ship/DAOLib.ini"] = Encoding.ASCII.GetBytes("[DAOLib]\nlog=1");

        Assert.Empty(await Find());
    }

    [Fact]
    public async Task AProgramFileThatIsGone_IsNamed()
    {
        await PlaceDaoLib();
        _files.Files.Remove("bin_ship/dinput8.dll");

        Assert.Equal(["bin_ship/dinput8.dll"], (await Find())[DaoLib]);
    }

    [Fact]
    public async Task AProgramFileSomethingElseReplaced_IsNamed()
    {
        await PlaceDaoLib();
        _files.Files["bin_ship/dinput8.dll"] = Encoding.ASCII.GetBytes("MZ another dinput8");

        Assert.Equal(["bin_ship/dinput8.dll"], (await Find())[DaoLib]);
    }

    /// <summary>Its row said the file had changed, and to turn the mod off and on again.</summary>
    [Fact]
    public async Task AProgramFileAsPlaced_WithAWrongSavedCheck_IsNotNamed()
    {
        await PlaceDaoLib();
        _files.Remembered["bin_ship/dinput8.dll"] = "0000";

        Assert.Empty(await Find());
    }

    [Fact]
    public async Task ADllWithAnotherExtension_CountsByHowTheLibraryClassifiedIt()
    {
        var addon = Encoding.ASCII.GetBytes("MZ luma");
        _library.Add("luma-0a1b2c3d", new LibraryModFile("Luma/Luma.addon", addon.Length, Sha(addon)) { Kind = ModFileKind.Program });
        await Record("luma-0a1b2c3d", ("bin_ship/Luma.addon", addon));
        _files.Files["bin_ship/Luma.addon"] = Encoding.ASCII.GetBytes("MZ another luma");

        Assert.Equal(["bin_ship/Luma.addon"], (await Find())["luma-0a1b2c3d"]);
    }

    [Fact]
    public async Task AFixInTheSameRecord_IsLeftToTheFixesPage()
    {
        var d3d9 = Encoding.ASCII.GetBytes("MZ dxvk");
        await Record(FixIds.LibraryId(FixIds.CreateEntryId(FixIds.Dxvk, "2.4", Sha(d3d9))), ("bin_ship/d3d9.dll", d3d9));
        _files.Files.Remove("bin_ship/d3d9.dll");

        Assert.Empty(await Find());
    }

    private static string Sha(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    private async Task PlaceDaoLib()
    {
        _library.Add(
            DaoLib,
            new LibraryModFile("DAO Lib/bin_ship/dinput8.dll", _dll.Length, Sha(_dll)) { Kind = ModFileKind.Program },
            new LibraryModFile("DAO Lib/bin_ship/DAOLib.ini", _ini.Length, Sha(_ini)));
        await Record(DaoLib, ("bin_ship/dinput8.dll", _dll), ("bin_ship/DAOLib.ini", _ini));
    }

    private async Task Record(string modId, params (string Path, byte[] Bytes)[] files)
    {
        foreach (var (path, bytes) in files)
        {
            _files.Files[path] = bytes;
        }

        var record = DeploymentRecord.Empty with { ActiveModIds = [modId], Files = [.. files.Select(f => new RecordedFile(f.Path, Sha(f.Bytes), modId))] };
        await _stores.SaveAsync(Install, record);
    }

    private async Task<IReadOnlyDictionary<string, IReadOnlyList<string>>> Find() =>
        (await new FindProgramsNotInEffect(_stores, _files, _library).ExecuteAsync(Install)).Value;

    private sealed class Library : IModLibrary
    {
        private readonly List<LibraryEntry> _entries = [];

        public void Add(string id, params LibraryModFile[] files) =>
            _entries.Add(new LibraryEntry(new LibraryMod(id, id, ModKind.GameProgram, files), $"{id}.zip", "abc", DateTimeOffset.UnixEpoch));

        public Task<Result<LibraryImport>> ImportAsync(string sourcePath, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<LibraryEntry>> ListAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<LibraryEntry>>(_entries);

        public Task<Result<string>> ReadTextAsync(string modId, string relativePath, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<Result<LibraryModFile>> StoreCombinedAsync(string fileName, string text, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
