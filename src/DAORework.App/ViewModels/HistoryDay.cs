namespace DAORework.App.ViewModels;

/// <summary>The changes of one day in History, newest first, under its name: <i>Today</i>, <i>Yesterday</i>, <i>1 December</i>.</summary>
public sealed record HistoryDay(string Name, IReadOnlyList<HistoryRow> Rows);
