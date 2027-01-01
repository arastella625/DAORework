using DAORework.Application.Abstractions;
using DAORework.Core.Saves;

namespace DAORework.Application.Saves;

/// <summary>A put-back worked out and ready to run, with its backup held open so it can't change meanwhile.</summary>
/// <param name="Folder">Where the saves are.</param>
/// <param name="Backup">The backup whose saves go in.</param>
/// <param name="Plan">What it does.</param>
/// <param name="Today">Every file in the saves folder now but programs, for the backup taken first: a put-back never replaces or removes a program.</param>
/// <param name="Touched">Every path a put-back of this kind could have been writing when it stopped.</param>
public sealed record OpenPutBack(SavesFolder Folder, IOpenSaveBackup Backup, SavesPutBackPlan Plan, IReadOnlyList<SaveFile> Today, IReadOnlyCollection<string> Touched) : IDisposable
{
    public void Dispose() => Backup.Dispose();
}
