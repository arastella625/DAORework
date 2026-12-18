using DAORework.Application.Abstractions;
using DAORework.Application.Mods.Backups;
using DAORework.Application.Mods.Changes;
using DAORework.Application.Tests.Fakes;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Backups;
using DAORework.Core.Mods.Library;
using DAORework.Core.Mods.Planning;
using Xunit;

namespace DAORework.Application.Tests.Mods.Changes;

/// <summary><i>Undo to here</i> (P2.11-11): a change and every one made to its folder since, newest first.</summary>
public sealed class UndoChangesToTests
{
    private const string Folder = "C:/Docs";

    private static readonly DeploymentRecord _first = new(["a"], [], []) { BackupId = "b0" };
    private static readonly DeploymentRecord _second = new(["a", "b"], [], []) { BackupId = "b1" };
    private static readonly DeploymentRecord _third = new(["a", "b", "c"], [], []) { BackupId = "b2" };

    private readonly InMemoryDeploymentStores _stores = new();
    private readonly OrderedBackupStore _backups = new();

    public UndoChangesToTests()
    {
        // Three changes, newest first: c turned on, then b, then a.
        _backups.Backups.AddRange([Backup("b2", _second), Backup("b1", _first), Backup("b0", DeploymentRecord.Empty)]);
    }

    [Fact]
    public async Task TheNewest_IsTheOnlyOneUndone()
    {
        await _stores.SaveAsync(Folder, _third);

        var result = await Undo().ExecuteAsync(new UndoChangesToRequest(Folder, "b2"));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(["b2"], _backups.Restored);
        Assert.Equal(_second, _stores.Saved);
    }

    [Fact]
    public async Task AnOlderOne_UndoesEveryChangeMadeSince_NewestFirst()
    {
        await _stores.SaveAsync(Folder, _third);

        var result = await Undo().ExecuteAsync(new UndoChangesToRequest(Folder, "B0")); // Ids are compared as the store names them.

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(["b2", "b1", "b0"], _backups.Restored);
        Assert.Same(DeploymentRecord.Empty, _stores.Saved);
    }

    [Fact]
    public async Task WhatEachPutBack_IsAddedUp()
    {
        await _stores.SaveAsync(Folder, _third);
        _backups.Reports["b2"] = new RestoreReport(2, 1, ["one.dds"]);
        _backups.Reports["b1"] = new RestoreReport(3, 4, ["two.dds"]);

        var report = (await Undo().ExecuteAsync(new UndoChangesToRequest(Folder, "b1"))).Value;

        Assert.Equal((5, 5), (report.Restored, report.Removed));
        Assert.Equal(["one.dds", "two.dds"], report.LeftInPlace);
    }

    [Fact]
    public async Task AChangeAlreadyUndone_IsntUndoneAgain()
    {
        await _stores.SaveAsync(Folder, _second); // b2's change was undone, so the record is the one from before it.

        var result = await Undo().ExecuteAsync(new UndoChangesToRequest(Folder, "b0"));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(["b1", "b0"], _backups.Restored);
    }

    [Theory]
    [InlineData("b9")] // There's no such change.
    [InlineData("b2")] // It was undone already.
    public async Task AChangeThatDoesntStand_Fails_ChangingNothing(string backupId)
    {
        await _stores.SaveAsync(Folder, _second);

        var result = await Undo().ExecuteAsync(new UndoChangesToRequest(Folder, backupId));

        Assert.Equal(DiagnosticCodes.ModBackupNotFound, result.Error!.Code);
        Assert.Empty(_backups.Restored);
        Assert.Same(_second, _stores.Saved);
    }

    [Fact]
    public async Task AChangeSinceThatCantBeUndone_StopsItBeforeAnythingChanges()
    {
        _backups.Backups[1] = Backup("b1", previous: null); // A backup from before backups kept the record.
        await _stores.SaveAsync(Folder, _third);

        var result = await Undo().ExecuteAsync(new UndoChangesToRequest(Folder, "b0")); // b2 could go, but b1 couldn't.

        Assert.Equal(DiagnosticCodes.ModBackupNotFound, result.Error!.Code);
        Assert.Empty(_backups.Restored);
    }

    [Fact]
    public async Task OneThatFails_StopsTheRest_AndSaysHowManyWent()
    {
        await _stores.SaveAsync(Folder, _third);
        _backups.FailOn = "b1";

        var result = await Undo().ExecuteAsync(new UndoChangesToRequest(Folder, "b0"));

        Assert.Equal(DiagnosticCodes.ModRestoreFailed, result.Error!.Code);
        Assert.Equal("locked The 1 change made after it was undone first.", result.Error.Message);
        Assert.Equal(["b2"], _backups.Restored);
        Assert.Equal(_second, _stores.Saved);
    }

    [Fact]
    public async Task TheFirstThatFails_IsPassedOnAsItIs()
    {
        await _stores.SaveAsync(Folder, _third);
        _backups.FailOn = "b2";

        var result = await Undo().ExecuteAsync(new UndoChangesToRequest(Folder, "b0"));

        Assert.Equal("locked", result.Error!.Message);
        Assert.Empty(_backups.Restored);
    }

    [Fact]
    public async Task WhileAChangeIsUnfinished_NothingIsUndone()
    {
        await _stores.SaveAsync(Folder, _third);
        await _stores.StartAsync(new(Folder, "b3", [], [], _third, _third));

        var result = await Undo().ExecuteAsync(new UndoChangesToRequest(Folder, "b1"));

        Assert.Equal(DiagnosticCodes.ModApplyUnfinished, result.Error!.Code);
        Assert.Empty(_backups.Restored);
    }

    private static DeploymentBackup Backup(string id, DeploymentRecord? previous) =>
        new(id, DateTimeOffset.UnixEpoch, Folder, []) { PreviousRecord = previous };

    private UndoChangesTo Undo() =>
        new(_stores, _backups, new RollBackModChange(_stores, _backups, new RestoreDeployment(_backups), _stores, new ThreeMods()));

    /// <summary>Restores nothing, but says which it was asked for, in order, and can fail one.</summary>
    private sealed class OrderedBackupStore : IDeploymentBackupStore
    {
        public List<DeploymentBackup> Backups { get; } = [];

        public List<string> Restored { get; } = [];

        public Dictionary<string, RestoreReport> Reports { get; } = [];

        public string? FailOn { get; set; }

        public Task<Result<DeploymentBackup>> SaveAsync(string documentsDirectory, IReadOnlyList<BackupTarget> targets, DeploymentRecord? previousRecord = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<DeploymentBackup>> ListAsync(string documentsDirectory, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DeploymentBackup>>([.. Backups]);

        public Task<Result<RestoreReport>> RestoreAsync(DeploymentBackup backup, CancellationToken cancellationToken = default)
        {
            if (backup.Id == FailOn)
            {
                return Task.FromResult(Result.Failure<RestoreReport>(new Error(DiagnosticCodes.ModRestoreFailed, "locked")));
            }

            Restored.Add(backup.Id);
            return Task.FromResult(Result.Success(Reports.GetValueOrDefault(backup.Id, new RestoreReport(1, 0, []))));
        }
    }

    private sealed class ThreeMods : IModLibrary
    {
        public Task<Result<LibraryImport>> ImportAsync(string sourcePath, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<LibraryEntry>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<LibraryEntry>>([Entry("a"), Entry("b"), Entry("c")]);

        public Task<Result<string>> ReadTextAsync(string modId, string relativePath, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        private static LibraryEntry Entry(string id) => new(new LibraryMod(id, id, ModKind.Override, []), $"{id}.zip", id, DateTimeOffset.UnixEpoch);

        public Task<Result<LibraryModFile>> StoreCombinedAsync(string fileName, string text, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
