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
    private readonly Mods _library = new();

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

        var result = await Undo().ExecuteAsync(new UndoChangesToRequest(Folder, "B0", "B2")); // Ids are compared as the store names them.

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

    [Fact]
    public async Task AChangeUndoneBeforeANewerOne_IsPassedOver()
    {
        _backups.Backups.Insert(0, Backup("b3", _second)); // b2 was undone, then this was made.
        await _stores.SaveAsync(Folder, new DeploymentRecord(["a", "b", "c"], [], []) { BackupId = "b3" });

        var result = await Undo().ExecuteAsync(new UndoChangesToRequest(Folder, "b1", "b3"));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(["b3", "b1"], _backups.Restored);
        Assert.Equal(_first, _stores.Saved);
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
    public async Task AChangeMadeSinceTheyWereAsked_StopsIt_ChangingNothing()
    {
        await _stores.SaveAsync(Folder, _third); // They were shown b1 as the newest, and b2 was made since.

        var result = await Undo().ExecuteAsync(new UndoChangesToRequest(Folder, "b0", "b1"));

        Assert.Equal(DiagnosticCodes.ModBackupNotFound, result.Error!.Code);
        Assert.EndsWith("Nothing was changed.", result.Error.Recommendation, StringComparison.Ordinal);
        Assert.Empty(_backups.Restored);
    }

    [Fact]
    public async Task AModGoneFromTheLibrary_IsFoundBeforeAnythingIsUndone()
    {
        _backups.Backups[1] = Backup("b1", new DeploymentRecord(["x"], [], [])); // Only the older change goes back to x, which is gone.
        await _stores.SaveAsync(Folder, _third);

        var result = await Undo().ExecuteAsync(new UndoChangesToRequest(Folder, "b1")); // b2 could go, but not b1.

        Assert.Equal(DiagnosticCodes.ModUndoNeedsRemovedMod, result.Error!.Code);
        Assert.StartsWith("X is no longer in your Library", result.Error.Message, StringComparison.Ordinal);
        Assert.EndsWith("Nothing was changed.", result.Error.Recommendation, StringComparison.Ordinal);
        Assert.Empty(_backups.Restored);
        Assert.Same(_third, _stores.Saved);
    }

    [Fact]
    public async Task OneThatFails_StopsTheRest_AndSaysHowManyWent_AndWhatWasKept()
    {
        await _stores.SaveAsync(Folder, _third);
        _backups.Reports["b2"] = new RestoreReport(1, 0, ["one.dds"]);
        _backups.FailOn = "b1";

        var result = await Undo().ExecuteAsync(new UndoChangesToRequest(Folder, "b0"));

        Assert.Equal(DiagnosticCodes.ModRestoreFailed, result.Error!.Code);
        Assert.Equal("locked The 1 change made after it was undone first. Left as they are, since they changed afterwards: one.dds.", result.Error.Message);
        Assert.Equal("Close the game.", result.Error.Recommendation); // Something was changed by then.
        Assert.Equal(["b2"], _backups.Restored);
        Assert.Equal(_second, _stores.Saved);
    }

    [Fact]
    public async Task TheFirstThatFails_IsPassedOnAsItIs()
    {
        await _stores.SaveAsync(Folder, _third);
        _backups.FailOn = "b2";

        var result = await Undo().ExecuteAsync(new UndoChangesToRequest(Folder, "b0"));

        Assert.Equal(("locked", "Close the game. Nothing was changed."), (result.Error!.Message, result.Error.Recommendation));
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
        new(_stores, _backups, new RollBackModChange(_stores, _backups, new RestoreDeployment(_backups), _stores, _library), _library);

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
                return Task.FromResult(Result.Failure<RestoreReport>(new Error(DiagnosticCodes.ModRestoreFailed, "locked", "Close the game. Nothing was changed.")));
            }

            Restored.Add(backup.Id);
            return Task.FromResult(Result.Success(Reports.GetValueOrDefault(backup.Id, new RestoreReport(1, 0, []))));
        }
    }

    /// <summary>The Library, with a, b and c in it to begin with.</summary>
    private sealed class Mods : IModLibrary
    {
        public List<string> Ids { get; } = ["a", "b", "c"];

        public Task<Result<LibraryImport>> ImportAsync(string sourcePath, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<LibraryEntry>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<LibraryEntry>>([.. Ids.Select(Entry)]);

        public Task<Result<string>> ReadTextAsync(string modId, string relativePath, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        private static LibraryEntry Entry(string id) => new(new LibraryMod(id, id, ModKind.Override, []), $"{id}.zip", id, DateTimeOffset.UnixEpoch);

        public Task<Result<LibraryModFile>> StoreCombinedAsync(string fileName, string text, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
