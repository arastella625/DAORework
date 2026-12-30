using System.IO.Abstractions.TestingHelpers;
using DAORework.Core.Diagnostics;
using DAORework.Infrastructure.Mods;
using DAORework.Infrastructure.Tests.Fakes;
using Microsoft.Extensions.Time.Testing;
using Xunit;
using static DAORework.Infrastructure.Tests.Mods.ModScenario;

namespace DAORework.Infrastructure.Tests.Mods;

public sealed class DocumentsScannerTests
{
    private readonly ModScenario _scenario = new();

    // An hour on from now, so the scenario's files have settled (ADR-0062).
    private readonly FakeTimeProvider _clock = new(DateTimeOffset.UtcNow.AddHours(1));

    [Fact]
    public async Task Scan_HashesThePathsThatExistListsHandPlacedOverridesAndRegisteredAddIns()
    {
        var snapshot = (await Scanner().ScanAsync(Documents, ["packages/core/override/DAORework/ui/ui.gda", "missing/file.dds"])).Value;

        Assert.Equal(Sha("ui v1"), snapshot.Hashes["packages/core/override/DAORework/ui/ui.gda"]);
        Assert.False(snapshot.Hashes.ContainsKey("missing/file.dds"));
        Assert.Equal(["My Mods/mine.dds"], snapshot.UnmanagedOverridePaths);
        Assert.Equal(["users_own"], snapshot.RegisteredAddInUids);
    }

    [Fact]
    public async Task Scan_AFileWithTheSameSizeAndTime_IsNotReadAgain()
    {
        var scanner = Scanner();
        const string ui = "packages/core/override/DAORework/ui/ui.gda";
        var path = _scenario.Full(Documents, ui);
        var written = _scenario.FileSystem.File.GetLastWriteTimeUtc(path);
        await scanner.ScanAsync(Documents, [ui]);

        _scenario.FileSystem.AddFile(path, new MockFileData("ui v9"));
        _scenario.FileSystem.File.SetLastWriteTimeUtc(path, written);

        Assert.Equal(Sha("ui v1"), (await scanner.ScanAsync(Documents, [ui])).Value.Hashes[ui]);
    }

    [Fact]
    public async Task Scan_FolderTheGameHasNotWrittenYet_IsEmpty()
    {
        var elsewhere = MockUnixSupport.Path(@"C:\Nobody\Documents\BioWare\Dragon Age");

        var snapshot = (await Scanner().ScanAsync(elsewhere, [])).Value;

        Assert.Empty(snapshot.UnmanagedOverridePaths);
        Assert.Empty(snapshot.RegisteredAddInUids);
    }

    [Fact]
    public async Task Scan_UnreadableAddInsList_Fails()
    {
        _scenario.Write(Documents, "Settings/AddIns.xml", "<AddInsList");

        Assert.Equal(DiagnosticCodes.ModScanFailed, (await Scanner().ScanAsync(Documents, [])).Error!.Code);
    }

    [Fact]
    public async Task Scan_LockedFile_Fails()
    {
        _scenario.FileSystem.AddFile(_scenario.Full(Documents, "x/locked.dds"), new MockFileData("x") { AllowedFileShare = FileShare.None });

        Assert.Equal(DiagnosticCodes.ModScanFailed, (await Scanner().ScanAsync(Documents, ["x/locked.dds"])).Error!.Code);
    }

    private DocumentsScanner Scanner() => new(_scenario.FileSystem, HashMemory.Start(_scenario.FileSystem, _clock));
}
