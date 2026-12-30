using DAORework.Core.Common;
using DAORework.Core.Saves;

namespace DAORework.App.ViewModels;

/// <summary>One backup in Saves' list (M5): when it was made, by the time converter, and how many saves and how big.</summary>
public sealed record SaveBackupRow(SaveBackup Backup)
{
    public DateTimeOffset At => Backup.CreatedAtUtc;

    /// <summary>Gets how many saves and how big, such as <i>17 saves · 44 MB</i>: the size alone when the zip can't be read.</summary>
    public string Says => Backup.Saves is { } saves ? $"{Counted.Of(saves, "save")} · {new ByteSize(Backup.SizeBytes)}" : $"{new ByteSize(Backup.SizeBytes)}";
}
