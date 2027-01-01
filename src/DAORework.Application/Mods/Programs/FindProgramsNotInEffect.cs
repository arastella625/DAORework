using DAORework.Application.Abstractions;
using DAORework.Application.Mods.Changes;
using DAORework.Core.Common;
using DAORework.Core.Fixes;
using DAORework.Core.Mods.Library;
using DAORework.Core.Mods.Planning;
using DAORework.Core.Mods.Safety;

namespace DAORework.Application.Mods.Programs;

/// <summary>
/// Which mods that run inside the game are no longer as they were placed (ADR-0033 §4): such a mod counts as on while
/// its <b>program files</b> match the folder's record, so a program file that is gone, or that something else changed,
/// is named here. A file the mod placed that isn't a program, such as an <c>.ini</c> the player edited, doesn't count.
/// Reads only.
/// </summary>
public sealed class FindProgramsNotInEffect
{
    private readonly IDeploymentRecordStore _records;
    private readonly IInstallFiles _files;
    private readonly IModLibrary _library;

    public FindProgramsNotInEffect(IDeploymentRecordStore records, IInstallFiles files, IModLibrary library)
    {
        _records = records;
        _files = files;
        _library = library;
    }

    /// <returns>Each mod id with its program files that are missing or changed, as paths in the install folder; empty when all are as placed.</returns>
    public async Task<Result<IReadOnlyDictionary<string, IReadOnlyList<string>>>> ExecuteAsync(string installDirectory, CancellationToken cancellationToken = default)
    {
        if (!(await _records.LoadAsync(installDirectory, cancellationToken)).TryGetValue(out var record, out var error))
        {
            return Result.Failure<IReadOnlyDictionary<string, IReadOnlyList<string>>>(error);
        }

        var mods = record.ActiveModIds.Where(id => !FixIds.IsFixEntry(id)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var placed = record.Files.Where(f => mods.Contains(f.ModId)).ToList();
        if (placed.Count == 0)
        {
            return Result.Success<IReadOnlyDictionary<string, IReadOnlyList<string>>>(new Dictionary<string, IReadOnlyList<string>>());
        }

        var library = await _library.ListAsync(cancellationToken);
        var programs = placed.Where(f => IsProgram(f, library)).ToList();
        if (!(await _files.HashAsync(installDirectory, [.. programs.Select(f => f.TargetPath)], cancellationToken)).TryGetValue(out var hashes, out error))
        {
            return Result.Failure<IReadOnlyDictionary<string, IReadOnlyList<string>>>(error);
        }

        hashes = await RecordedCopies.ReadAgainAsync(_files, installDirectory, record, hashes, cancellationToken);
        return Result.Success<IReadOnlyDictionary<string, IReadOnlyList<string>>>(programs
            .Where(f => !hashes.TryGetValue(f.TargetPath, out var sha) || !string.Equals(sha, f.Sha256, StringComparison.OrdinalIgnoreCase))
            .GroupBy(f => f.ModId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)[.. g.Select(f => f.TargetPath)], StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>
    /// As the Library classified the copy it placed, by its hash, so a DLL with another extension (Luma's <c>.addon</c>)
    /// counts. A mod no longer in the Library falls back to the file's extension.
    /// </summary>
    private static bool IsProgram(RecordedFile placed, IReadOnlyList<LibraryEntry> library)
    {
        var copy = library
            .FirstOrDefault(e => string.Equals(e.Mod.Id, placed.ModId, StringComparison.OrdinalIgnoreCase))?.Mod.Files
            .FirstOrDefault(f => string.Equals(f.Sha256, placed.Sha256, StringComparison.OrdinalIgnoreCase));
        return copy is null ? ProgramFiles.IsProgram(placed.TargetPath) : ProgramFiles.IsProgram(copy);
    }
}
