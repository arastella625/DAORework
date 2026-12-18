namespace DAORework.Application.Mods.Changes;

/// <summary>
/// Undoes the change whose backup is <paramref name="BackupId"/> in <paramref name="Folder"/> (a documents folder for
/// mods, an install folder for fixes), and every change made to that folder since it.
/// </summary>
public sealed record UndoChangesToRequest(string Folder, string BackupId);
