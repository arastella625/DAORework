using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Saves;
using Microsoft.Extensions.Logging;

namespace DAORework.Application.Saves;

/// <summary>
/// Backs up the saves there are before others are put back (ADR-0068 §3), and reads it back in full: a put-back whose
/// <i>Undo</i> would be refused never starts. With no saves yet it holds only its
/// manifest, so <i>Undo</i> works all the same. It never runs retention.
/// </summary>
public sealed class BackUpBeforePutBack(ISaveBackupStore store, ISaveBackupReader reader, ILogger<BackUpBeforePutBack> logger)
{
    public async Task<Result<SaveBackup>> ExecuteAsync(OpenPutBack work, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(work);
        var profile = work.Folder.Profile.Name;
        var about = new SaveBackupManifest
        {
            PutBackFrom = work.Backup.FileName,
            IsUndo = work.Plan.IsUndo,
            Created = [.. work.Plan.Writes.Where(file => file.ReplacesSha256 is null).Select(file => file.Path)],
        };
        if (!(await store.CreateAsync(profile, work.Today, about, cancellationToken)).TryGetValue(out var before, out var error))
        {
            return Result.Failure<SaveBackup>(PutBackErrors.BackupFirst(error));
        }

        if (await CheckAsync(profile, before, work, cancellationToken) is { } wrong)
        {
            await DiscardAsync(before, cancellationToken);
            return Result.Failure<SaveBackup>(PutBackErrors.BackupFirst(wrong));
        }

        return Result.Success(before);
    }

    /// <summary>Deletes the backup again when the put-back never started, so History doesn't tell of one.</summary>
    public async Task DiscardAsync(SaveBackup before, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(before);
        try
        {
            await store.DeleteAsync(before, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A virus scanner may be reading it. It's a whole backup of the saves there are, and why nothing was put back matters more.
            logger.LogWarning(exception, "The backup {Backup} couldn't be removed again.", before.FileName);
        }
    }

    // What is replaced has to be in it exactly as the plan found it, or undoing would bring back something else.
    private async Task<Error?> CheckAsync(string profile, SaveBackup before, OpenPutBack work, CancellationToken cancellationToken)
    {
        if (!(await reader.OpenAsync(profile, before.FileName, cancellationToken)).TryGetValue(out var backup, out var error))
        {
            return error;
        }

        using (backup)
        {
            if (!(await backup.HashAsync(cancellationToken)).TryGetValue(out var hashes, out error))
            {
                return error;
            }

            var lost = work.Plan.Writes.Select(file => (file.Path, Sha256: file.ReplacesSha256)).Concat(work.Plan.Removals.Select(file => (file.Path, Sha256: (string?)file.Sha256)))
                .Any(file => file.Sha256 is not null && !(hashes.TryGetValue(file.Path, out var kept) && string.Equals(kept, file.Sha256, StringComparison.OrdinalIgnoreCase)));
            return lost ? PutBackErrors.Changed : null;
        }
    }
}
