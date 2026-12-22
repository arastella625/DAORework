using System.Globalization;
using DAORework.App.Views;

namespace DAORework.App.ViewModels;

/// <summary>
/// When a change in History was made, as a person says it (docs/VOICE.md rule 5), both times local: the day it's
/// under, <i>Today</i>, <i>Yesterday</i>, <i>1 December</i> or <i>28 November 2025</i>, and on its row the time,
/// <i>20:33</i>, or <i>Just now</i> and <i>5 minutes ago</i> within the hour. Pure.
/// </summary>
public static class HistoryWhen
{
    public static string Day(DateTimeOffset when, DateTimeOffset now) => (now.Date - when.Date).Days switch
    {
        0 => "Today",
        1 => "Yesterday",
        _ when when.Year == now.Year => when.ToString("d MMMM", CultureInfo.InvariantCulture),
        _ => when.ToString("d MMMM yyyy", CultureInfo.InvariantCulture),
    };

    public static string Time(DateTimeOffset when, DateTimeOffset now)
    {
        var ago = now - when;
        return ago >= TimeSpan.Zero && ago < TimeSpan.FromHours(1)
            ? FriendlyTime.Of(when, now)
            : when.ToString("HH:mm", CultureInfo.InvariantCulture);
    }
}
