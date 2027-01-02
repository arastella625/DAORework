using DAORework.Application.Abstractions;
using DAORework.Application.Documents;
using DAORework.Core.Common;
using DAORework.Core.Mods.Library;

namespace DAORework.Application.Mods.Library;

/// <summary>What is on in every documents folder the profiles name (ADR-0039). A record that can't be read stops the caller: nothing is removed on a guess.</summary>
public sealed class CopyFolders
{
    private readonly ProfileDocumentsFolders _folders;
    private readonly IDeploymentRecordStore _records;
    private readonly IApplyJournalStore _journals;
    private readonly SameFolder _same;

    public CopyFolders(ProfileDocumentsFolders folders, IDeploymentRecordStore records, IApplyJournalStore journals, SameFolder same)
    {
        _folders = folders;
        _records = records;
        _journals = journals;
        _same = same;
    }

    /// <param name="selected">The folder in use, read even if no profile names it yet.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    public async Task<Result<IReadOnlyList<FolderMods>>> ReadAsync(string? selected, CancellationToken cancellationToken = default)
    {
        // The folder in use comes first, so it stays when a profile reaches it through a link.
        var paths = (await _folders.ReadAsync(cancellationToken)).Prepend(selected).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase);
        var folders = new List<FolderMods>();
        foreach (var path in paths)
        {
            if (!(await _records.LoadAsync(path, cancellationToken)).TryGetValue(out var record, out var error))
            {
                return Result.Failure<IReadOnlyList<FolderMods>>(error);
            }

            var read = new FolderMods(path, record.ActiveModIds, await _journals.LoadAsync(path, cancellationToken) is not null);
            if (!folders.Any(f => IsOneFolder(f, read)))
            {
                folders.Add(read);
            }
        }

        return Result.Success<IReadOnlyList<FolderMods>>(folders);
    }

    /// <summary>A folder and a link to it, unless each still has mods of its own on (ADR-0012, amended): then both count.</summary>
    private bool IsOneFolder(FolderMods one, FolderMods other) =>
        one.Unfinished == other.Unfinished
        && one.ActiveModIds.SequenceEqual(other.ActiveModIds, StringComparer.OrdinalIgnoreCase)
        && _same.AreSame(one.DocumentsDirectory, other.DocumentsDirectory);
}
