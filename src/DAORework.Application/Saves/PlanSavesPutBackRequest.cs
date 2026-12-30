namespace DAORework.Application.Saves;

/// <param name="ProfileName">The profile whose saves they are.</param>
/// <param name="BackupFile">The backup's file name.</param>
/// <param name="IsUndo">Whether the put-back that backup was taken before is undone, so what it added goes away too.</param>
public sealed record PlanSavesPutBackRequest(string ProfileName, string BackupFile, bool IsUndo = false);
