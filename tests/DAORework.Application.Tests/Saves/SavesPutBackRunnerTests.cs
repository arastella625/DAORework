using DAORework.Application.Abstractions;
using DAORework.Application.Saves;
using DAORework.Application.Tests.Fakes;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Profiles;
using DAORework.Core.Saves;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DAORework.Application.Tests.Saves;

/// <summary>The order a put-back works in (ADR-0068 §3): the note, each file with the game asked about first, then the note goes.</summary>
public sealed class SavesPutBackRunnerTests
{
    private static readonly SavesPutBackJournal _journal = new("a.zip", "b.zip", IsUndo: false) { SavesFolder = TestPaths.Root("Characters") };
    private static readonly RuntimeProfile _profile = new() { Name = "A" };

    private readonly InMemorySavesPutBackJournals _journals = new();
    private readonly Recorder _recorder;
    private readonly SavesPutBackRunner _runner;

    public SavesPutBackRunnerTests()
    {
        _recorder = new Recorder(_journals);
        _runner = new SavesPutBackRunner(_recorder, _journals, _recorder, NullLogger<SavesPutBackRunner>.Instance);
    }

    [Fact]
    public async Task Run_AsksAboutTheGameBeforeEachFile_AndTheNoteIsThereUntilTheEnd()
    {
        Assert.True((await _runner.StartAsync(_profile, _journal)).IsSuccess);
        Assert.True((await _runner.RunAsync(Work())).IsSuccess);

        Assert.Equal(["game?", "game?", "write 1.das, noted", "game?", "write 2.das, noted", "game?", "remove 3.das, noted"], _recorder.Did);
        Assert.Null(_journals.Journal);
    }

    [Fact]
    public async Task Run_AFileFails_StopsThere_AndKeepsTheNote()
    {
        await _runner.StartAsync(_profile, _journal);
        _recorder.Fails = "2.das";

        var stopped = await _runner.RunAsync(Work());

        Assert.Equal(DiagnosticCodes.SavePutBackFailed, stopped.Error?.Code);
        Assert.Equal("The disk is full.", stopped.Error?.Message); // Saves has a card that says it didn't finish.
        Assert.DoesNotContain("remove 3.das, noted", _recorder.Did);
        Assert.Equal(_journal, _journals.Journal);
    }

    [Fact]
    public async Task Start_WithTheGameOpen_OrOneUnfinished_WritesNoNote()
    {
        _recorder.IsOpen = true;
        Assert.Equal(DiagnosticCodes.SavePutBackGameRunning, (await _runner.StartAsync(_profile, _journal)).Error?.Code);
        Assert.Null(_journals.Journal);

        (_recorder.IsOpen, _journals.Journal) = (false, _journal);
        Assert.Equal(DiagnosticCodes.SavePutBackUnfinished, (await _runner.StartAsync(_profile, _journal with { BackupFile = "c.zip" })).Error?.Code);
        Assert.Equal(_journal, _journals.Journal);
    }

    [Fact]
    public async Task Settle_WithTheGameOpen_ClearsNothing_AndAFolderItCantClear_WritesNothing()
    {
        _recorder.IsOpen = true;
        Assert.Equal(DiagnosticCodes.SavePutBackGameRunning, (await _runner.SettleAsync(Work())).Error?.Code);
        Assert.Equal(["game?"], _recorder.Did);

        (_recorder.IsOpen, _recorder.Fails) = (false, "leftovers");
        Assert.Equal(DiagnosticCodes.SavePutBackFailed, (await _runner.SettleAsync(Work())).Error?.Code);
        Assert.Equal(["game?", "game?", "clear leftovers"], _recorder.Did);
    }

    [Theory]
    [InlineData(false, null)]
    [InlineData(false, "leftovers")]
    [InlineData(true, null)]
    public async Task SetAside_MovesTheNote_WhateverIsHalfWritten_AndTouchesNothingWhileTheGameIsOpen(bool open, string? fails)
    {
        await _runner.StartAsync(_profile, _journal);
        _recorder.Did.Clear();
        (_recorder.IsOpen, _recorder.Fails) = (open, fails);

        Assert.True((await _runner.SetAsideAsync(Work().Folder, TestPaths.Root("Characters"), ["1.das"])).IsSuccess);

        Assert.Null(_journals.Journal);
        Assert.Equal(open ? ["game?"] : ["game?", "clear leftovers"], _recorder.Did);
    }

    [Fact]
    public async Task TheNoteCantBeWrittenOrDeleted_IsAFailure_NotAnException()
    {
        _journals.Fails = new UnauthorizedAccessException("Denied.");

        Assert.Equal((DiagnosticCodes.SavePutBackFailed, "Denied."), Told(await _runner.StartAsync(_profile, _journal)));
        Assert.Equal((DiagnosticCodes.SavePutBackFailed, "Denied."), Told(await _runner.RunAsync(Work())));
    }

    private static (string? Code, string? Cause) Told(Result result) => (result.Error?.Code, result.Error?.Cause);

    private static OpenPutBack Work()
    {
        static PutBackFile File(string path) => new(new SaveBackupEntry(path, 1, DateTimeOffset.UnixEpoch), "x", null);
        var plan = new SavesPutBackPlan { BackupFile = "a.zip", MadeAtUtc = DateTimeOffset.UnixEpoch, Writes = [File("1.das"), File("2.das")], Removals = [new PutBackRemoval("3.das", "x")] };
        return new OpenPutBack(new SavesFolder(_profile, TestPaths.Root("Characters"), TestPaths.Root("Characters"), null), new FakeOpenBackup(), plan, [], []);
    }

    private sealed class Recorder(InMemorySavesPutBackJournals journals) : ISavesFolderWriter, IGameProcesses
    {
        public List<string> Did { get; } = [];

        public string? Fails { get; set; }

        public bool IsOpen { get; set; }

        public bool IsGameRunning(RuntimeProfile profile)
        {
            Did.Add("game?");
            return IsOpen;
        }

        public Task<Result> WriteAsync(string characters, PutBackFile file, Func<Stream> open, CancellationToken cancellationToken = default) => NoteAsync($"write {file.Path}", file.Path);

        public Task<Result> RemoveAsync(string characters, PutBackRemoval file, CancellationToken cancellationToken = default) => NoteAsync($"remove {file.Path}", file.Path);

        public Result RemoveLeftovers(string characters, IEnumerable<string> paths)
        {
            Did.Add("clear leftovers");
            return Ended("leftovers");
        }

        private Task<Result> NoteAsync(string what, string path)
        {
            Did.Add(journals.Journal is null ? what : $"{what}, noted");
            return Task.FromResult(Ended(path));
        }

        private Result Ended(string what) => what == Fails ? Result.Failure(new Error(DiagnosticCodes.SavePutBackFailed, "The disk is full.")) : Result.Success();
    }
}
