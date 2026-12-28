using DAORework.Core.Saves;
using Xunit;

namespace DAORework.Core.Tests.Saves;

/// <summary>A put-back in a player's words (ADR-0068 §2).</summary>
public sealed class SavesPutBackTextTests
{
    private static readonly DateTimeOffset _made = new(2026, 9, 1, 18, 5, 0, TimeSpan.Zero);

    [Fact]
    public void Lines_SayWhatComesBack_WhatIsReplaced_AndWhatStays()
    {
        var plan = Plan(Write("Lyra", "QuickSave", replaces: true), Write("Lyra", "AutoSave", replaces: true), Write("Lyra", "Slot_4", replaces: true)) with
        {
            Stays = [Stay("Slot_8", _made.AddDays(1)), Stay("Slot_9", _made.AddDays(1)), new TodaysSaveFile("Lyra/Saves/Slot_9/screen.dds", _made)],
        };

        Assert.Equal(
            [
                "Lyra: 3 saves come back.",
                "Your quick save and autosave go back to this backup's.",
                "1 save in Slot 4 is replaced.",
                "2 saves are newer than this backup and stay as they are.",
            ],
            SavesPutBackText.Lines(plan));
    }

    [Fact]
    public void Lines_TwoCharacters_AreEachNamed()
    {
        var plan = Plan(Write("Lyra", "QuickSave", replaces: true), Write("Duncan", "Slot_1", replaces: true), Write("Duncan", "Slot_2", replaces: true));

        Assert.Equal(
            ["Lyra: 1 save comes back.", "Duncan: 2 saves come back.", "Lyra's quick save goes back to this backup's.", "Duncan: 2 saves in Slot 1 and Slot 2 are replaced."],
            SavesPutBackText.Lines(plan));
    }

    [Fact]
    public void Lines_Undo_SayWhatGoesAwayAgain_AndWhatWasSavedSince()
    {
        var plan = Plan(Write("Lyra", "QuickSave", replaces: true)) with
        {
            IsUndo = true,
            Removals = [new PutBackRemoval("Lyra/Saves/Slot_2/Slot_2.das", "x"), new PutBackRemoval("Lyra/Saves/Slot_2/screen.dds", "x")],
            SavedSince = [Stay("Slot_3", _made)],
        };

        Assert.Equal(
            ["Lyra: 1 save comes back.", "Your quick save goes back to how it was.", "1 save that came back goes away again.", "1 save you've made since then stays as it is."],
            SavesPutBackText.Lines(plan));
    }

    [Fact]
    public void Lines_UndoOfAnOlderOne_FirstSayItGoesBackToBeforeTheNewerToo()
    {
        var plan = Plan(Write("Lyra", "QuickSave", replaces: true)) with { IsUndo = true, PutBackSince = true };

        Assert.Equal("You've put saves back again since then. This goes back to before that too.", SavesPutBackText.Lines(plan)[0]);
        Assert.Equal(["Your saves are already as they were before it."], SavesPutBackText.Lines(Plan() with { IsUndo = true, PutBackSince = true }));
    }

    [Theory]
    [InlineData(false, "These saves are already in your game.")]
    [InlineData(true, "Your saves are already as they were before it.")]
    public void Lines_NothingToDo_SaySo(bool isUndo, string said)
    {
        Assert.Equal([said], SavesPutBackText.Lines(Plan() with { IsUndo = isUndo }));
    }

    [Fact]
    public void Lines_AnOlderSaveTheBackupLacks_IsntCalledNewer()
    {
        Assert.Contains("1 save isn't in this backup and stays as it is.", SavesPutBackText.Lines(Plan() with { Stays = [Stay("Slot_1", _made.AddDays(-1))] }));
    }

    [Fact]
    public void Details_NameEveryFile()
    {
        var plan = Plan(Write("Lyra", "QuickSave", replaces: true), Write("Lyra", "Slot_1", replaces: false)) with
        {
            Removals = [new PutBackRemoval("a.das", "x")],
            SavedSince = [new TodaysSaveFile("b.das", _made)],
        };

        Assert.Equal(
            ["Replaced: Lyra/Saves/QuickSave/QuickSave.das (2 KB)", "Comes back: Lyra/Saves/Slot_1/Slot_1.das (2 KB)", "Goes away: a.das", "Saved since, so it stays: b.das"],
            SavesPutBackText.Details(plan).Select(line => line.Replace("2.0 KB", "2 KB", StringComparison.Ordinal)));
    }

    private static SavesPutBackPlan Plan(params PutBackFile[] writes) => new() { BackupFile = "b.zip", MadeAtUtc = _made, Writes = writes };

    private static PutBackFile Write(string character, string save, bool replaces) =>
        new(new SaveBackupEntry($"{character}/Saves/{save}/{save}.das", 2048, _made), "old", replaces ? "new" : null);

    private static TodaysSaveFile Stay(string save, DateTimeOffset written) => new($"Lyra/Saves/{save}/{save}.das", written);
}
