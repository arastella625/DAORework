using DAORework.Application.Abstractions;
using DAORework.Core.Common;

namespace DAORework.Application.Saves;

/// <summary>
/// Finds a profile's saves folder and keeps everything else in DAORework off it (ADR-0068, amended): while saves are put
/// back or settled, and while they are backed up, as a backup made during a put-back would hold a mix.
/// </summary>
public sealed class HoldSavesFolder(FindSavesFolder find, ISavesFolderLock locks)
{
    public async Task<Result<HeldSavesFolder>> ExecuteAsync(string profileName, CancellationToken cancellationToken = default)
    {
        if (!(await find.ExecuteAsync(profileName, cancellationToken)).TryGetValue(out var folder, out var error))
        {
            return Result.Failure<HeldSavesFolder>(error);
        }

        IDisposable? hold = null;
        try
        {
            var locked = folder.RealPath;
            hold = locks.TryTake(locked);
            if (hold is null)
            {
                return Result.Failure<HeldSavesFolder>(PutBackErrors.Busy);
            }

            // Looked at again now that nothing else can start: a put-back may have started, or finished, since.
            if (!(await find.ExecuteAsync(profileName, cancellationToken)).TryGetValue(out folder, out error))
            {
                return Result.Failure<HeldSavesFolder>(error);
            }

            if (!string.Equals(folder.RealPath, locked, StringComparison.OrdinalIgnoreCase))
            {
                return Result.Failure<HeldSavesFolder>(PutBackErrors.FolderChanged); // The lock is on the other one.
            }

            var held = new HeldSavesFolder(folder, hold);
            hold = null;
            return Result.Success(held);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Result.Failure<HeldSavesFolder>(PutBackErrors.CantLook(exception.Message));
        }
        finally
        {
            hold?.Dispose();
        }
    }
}
