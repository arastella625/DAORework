namespace DAORework.Application.Mods.Changes;

/// <summary>
/// Undoes the change whose backup is <paramref name="BackupId"/> in <paramref name="Folder"/> (a documents folder for
/// mods, an install folder for fixes), and every change made to that folder since it. <paramref name="NewestId"/> is
/// the newest change the person was shown, if they were asked: a change made since then stops it, so that what is
/// undone is what they were told.
/// </summary>
public sealed record UndoChangesToRequest(string Folder, string BackupId, string? NewestId = null);
