using DAORework.Core.Mods.Library;

namespace DAORework.Infrastructure.Mods;

/// <summary>A download being imported (P2-07): its display name, the SHA-256 that identifies it, and its files by <c>/</c> path.</summary>
internal abstract class ModSource : IDisposable
{
    protected ModSource(string name, string sha256)
    {
        Name = name;
        Sha256 = sha256;
    }

    public string Name { get; }

    /// <summary>Gets the name to give the mod: the file's without its extension, which a folder's name doesn't have.</summary>
    public virtual string Stem => Path.GetFileNameWithoutExtension(Name);

    public string Sha256 { get; }

    /// <summary>Gets the file the player downloaded, which is the outer one for a wrapped <c>.dazip</c>; null for a folder or files from the game.</summary>
    public DownloadedFile? Download { get; init; }

    public abstract IReadOnlyList<string> Files { get; }

    /// <summary>Gets the total size of the files once extracted.</summary>
    public abstract long TotalBytes { get; }

    public abstract Stream Open(string file);

    /// <summary>Hands each of <see cref="Files"/> to <paramref name="copy"/> once, in whatever order the source reads fastest.</summary>
    public virtual async Task CopyEachAsync(Func<string, Stream, Task> copy, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(copy);
        foreach (var file in Files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await using var input = Open(file);
            await copy(file, input);
        }
    }

    public virtual void Dispose()
    {
    }
}
