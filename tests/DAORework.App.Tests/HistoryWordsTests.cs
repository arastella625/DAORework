using DAORework.App.ViewModels;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>What History says (P2.11-11): its days and times, the sheet for more than one change, and which go together.</summary>
public sealed class HistoryWordsTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 18, 21, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("2026-12-18T00:05:00+00:00", "Today")]
    [InlineData("2026-12-17T23:59:00+00:00", "Yesterday")]
    [InlineData("2026-12-01T21:02:00+00:00", "1 December")]
    [InlineData("2025-11-28T19:45:00+00:00", "28 November 2025")]
    public void Day_IsSaidAsAPersonSaysIt(string when, string said) =>
        Assert.Equal(said, HistoryWhen.Day(DateTimeOffset.Parse(when, System.Globalization.CultureInfo.InvariantCulture), _now));

    [Theory]
    [InlineData(0, "Just now")]
    [InlineData(5, "5 minutes ago")]
    [InlineData(59, "59 minutes ago")]
    [InlineData(60, "20:00")]
    [InlineData(60 * 30, "15:00")]
    public void Time_IsTheClock_ButWithinTheHour(int minutesAgo, string said) =>
        Assert.Equal(said, HistoryWhen.Time(_now.AddMinutes(-minutesAgo), _now));

    [Fact]
    public void Each_NamesEveryChange_NewestFirst_ThenWhatStays()
    {
        BackupRow[] rows = [new("b1", _now, "Before it: Hair Pack", "Turned on Red Boots"), new("b0", _now, "Before it: no mods")];

        Assert.Equal("Undoes “Turned on Red Boots”.\nUndoes “a change”.\nYour fixes and saves don't change.", UndoWords.Each(rows, "Your fixes and saves don't change."));
        Assert.Equal("Undo 2 changes", UndoWords.Title(rows.Length));
    }

    [Theory]
    [InlineData("Turned on Blue Hair", 1, "Undone: Turned on Blue Hair.")]
    [InlineData(null, 1, "Undone: the change that stopped.")]
    [InlineData("3 changes", 3, "Undid 3 changes.")]
    public void Done_SaysWhatWasUndone(string? change, int count, string said) =>
        Assert.Equal(said, UndoWords.Done(new ChangeUndoneEventArgs(change, count)));

    [Fact]
    public void Done_NamesTheFilesKept_AsThePlayerChangedThem() =>
        Assert.Equal(
            "Undid 2 changes. Left as they are, since they changed afterwards: boots.dds, hair.dds.",
            UndoWords.Done(new ChangeUndoneEventArgs("2 changes", 2, ["boots.dds", "hair.dds"])));

    [Fact]
    public void Chain_IsTheChangeAndEveryOneSince_NewestFirst()
    {
        BackupRow[] rows = [new("b2", _now, "c"), new("b1", _now, "b"), new("b0", _now, "a")];

        Assert.Equal(["b2", "b1"], UndoChain.Of(rows, rows[1]).Select(r => r.Id));
        Assert.Equal(["b2"], UndoChain.Of(rows, rows[0]).Select(r => r.Id));
        Assert.Equal(["b9"], UndoChain.Of(rows, new("b9", _now, "gone")).Select(r => r.Id)); // One no longer listed is itself alone.
    }

    [Fact]
    public void Show_Everything_ShowsEveryKind_AndAKind_OnlyItself_NamedAsItsTab()
    {
        var choices = HistoryShowChoice.Each();

        Assert.Equal(["Everything", "Mods", "Fixes", "Saves"], choices.Select(c => c.ToString()));
        Assert.True(choices[0].Shows(HistoryKind.Fixes));
        Assert.True(choices[1].Shows(HistoryKind.Mods));
        Assert.False(choices[1].Shows(HistoryKind.Fixes));
        Assert.False(choices[2].Shows(HistoryKind.Mods));

        choices[2].Count(1);
        Assert.Equal("Fixes (1)", choices[2].Label);
        Assert.NotSame(choices[0], HistoryShowChoice.Each()[0]); // Each window counts its own.
    }
}
