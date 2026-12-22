using DAORework.App.ViewModels;
using DAORework.Application.Saves;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>Each sentence the top card on Saves can say (M5), for the saves it was told about.</summary>
public sealed class SavesWordsTests
{
    public static TheoryData<int, int, bool, string, string> Said => new()
    {
        { 17, 0, true, "Your saves are backed up", "All 17 of them, just now." },
        { 17, 0, false, "Your saves are backed up", "All 17 of them are in your newest backup." },
        { 1, 0, true, "Your saves are backed up", "Your one save, just now." },
        { 1, 0, false, "Your saves are backed up", "Your one save is in your newest backup." },
        { 17, 1, false, "1 save isn't backed up", "You've played since your newest backup." },
        { 17, 3, false, "3 saves aren't backed up", "You've played since your newest backup." },
        { 0, 0, false, "Your saves are backed up", "There are no saves in your game's folder now. Your backups still have them." },
    };

    [Theory]
    [MemberData(nameof(Said))]
    public void WithABackup_TheCardSaysHowTheSavesStand(int saves, int notBackedUp, bool justNow, string headline, string words)
    {
        var count = new SavesNotBackedUp(saves, notBackedUp, HasBackups: true);

        Assert.Equal(headline, SavesWords.Headline(backingUp: false, count));
        Assert.Equal(words, SavesWords.Words(backingUp: false, count, justNow));
    }

    [Theory]
    [InlineData(17, "All 17 of them are in your backups.")]
    [InlineData(1, "Your one save is in your backups.")]
    public void AfterAPutBack_TheyreInAnOlderBackup_SoItDoesntSayTheNewest(int saves, string words)
    {
        var count = new SavesNotBackedUp(saves, 0, HasBackups: true) { NewestIsBeforePutBack = true };

        Assert.Equal(words, SavesWords.Words(backingUp: false, count, justNow: false));
    }

    [Theory]
    [InlineData("", null)]
    [InlineData("Lyra/guide.url", "Left out guide.url: it's a program or a shortcut, not a save.")]
    [InlineData("a.lnk|b.lnk", "Left out a.lnk and b.lnk: they're programs or shortcuts, not saves.")]
    [InlineData("a.lnk|b.lnk|c.lnk|d.lnk|e.lnk", "Left out a.lnk, b.lnk, c.lnk and 2 more: they're programs or shortcuts, not saves.")]
    public void WhatABackupLeftOut_IsNamed(string programs, string? words)
    {
        Assert.Equal(words, SavesWords.LeftOut(programs.Split('|', StringSplitOptions.RemoveEmptyEntries)));
    }

    [Fact]
    public void WhileBackingUp_ItSaysSo_WhateverWasCounted()
    {
        Assert.Equal("Backing up your saves", SavesWords.Headline(backingUp: true, null));
        Assert.Equal("This takes a moment.", SavesWords.Words(backingUp: true, new SavesNotBackedUp(3, 3, false), justNow: false));
    }

    [Fact]
    public void WithNoBackup_OrNothingCounted_TheCardSaysNothing_AsTheLedgerOrTheListSpeaks()
    {
        Assert.Null(SavesWords.Headline(backingUp: false, new SavesNotBackedUp(3, 3, HasBackups: false)));
        Assert.Null(SavesWords.Words(backingUp: false, null, justNow: false));
    }
}
