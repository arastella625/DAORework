using System.IO.Abstractions;
using System.Security.Cryptography;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;

namespace DAORework.Infrastructure.Mods;

/// <summary>
/// Opens the <c>.dazip</c> a download wraps, such as a Nexus <c>.zip</c> holding one. It is copied to a file in the
/// library's <c>.import-temp</c> folder rather than into memory, with one size budget shared by every layer and a limit
/// on how many layers deep it goes. The file is deleted when the source it opens is disposed; files left by an import
/// that was killed part way are cleared when the next import starts.
/// </summary>
internal sealed class WrappedDazipUnwrapper
{
    /// <summary>Below the 16 GiB a mod in the library may hold (<see cref="FolderModLibrary.MaxBytes"/>), and far above any real mod.</summary>
    private const long MaxBytes = 10L * 1024 * 1024 * 1024;

    /// <summary>A <c>.dazip</c> in the download, and up to two more inside that: more than any mod is known to wrap.</summary>
    private const int MaxLayers = 3;

    private readonly IFileSystem _fileSystem;
    private readonly string _folder;

    public WrappedDazipUnwrapper(IFileSystem fileSystem, string root)
    {
        _fileSystem = fileSystem;
        _folder = fileSystem.Path.Combine(root, ".import-temp");
    }

    public static Budget Start { get; } = new(MaxLayers, MaxBytes);

    /// <summary>
    /// Deletes what a killed import left. A file another import still has open is only marked: each one is opened to
    /// allow that, and keeps working until that import closes it.
    /// </summary>
    public void ClearLeftovers()
    {
        if (!_fileSystem.Directory.Exists(_folder))
        {
            return;
        }

        foreach (var leftover in _fileSystem.Directory.EnumerateFiles(_folder, "*.tmp"))
        {
            _fileSystem.File.Delete(leftover);
        }
    }

    /// <summary>The wrapped <c>.dazip</c> opened from its temporary file, and the budget left for anything inside it.</summary>
    public async Task<Result<(ModSource Inner, Budget Left)>> OpenAsync(ModSource outer, string dazip, Budget budget, CancellationToken cancellationToken)
    {
        if (budget.Layers == 0)
        {
            return Refused(
                $"{outer.Name} has a .dazip inside a .dazip, more layers deep than DAORework opens.",
                "Extract it with an archive tool such as 7-Zip until you reach the .dazip with the mod in it, then add that.");
        }

        _fileSystem.Directory.CreateDirectory(_folder);
        var temporary = _fileSystem.FileStream.New(
            _fileSystem.Path.Combine(_folder, $"{Guid.NewGuid():N}.tmp"),
            FileMode.CreateNew,
            FileAccess.ReadWrite,
            FileShare.Delete,
            bufferSize: 81920,
            FileOptions.Asynchronous | FileOptions.DeleteOnClose);
        try
        {
            bool fits;
            await using (var input = outer.Open(dazip))
            {
                fits = await BoundedStreamCopy.CopyAsync(input, temporary, budget.Bytes, cancellationToken);
            }

            if (!fits)
            {
                await temporary.DisposeAsync();
                return Refused(
                    $"{outer.Name} holds a .dazip bigger than any mod DAORework accepts.",
                    "It may be damaged. Download it again from the mod's page.");
            }

            var bytes = temporary.Length;
            temporary.Position = 0;
            var sha = Convert.ToHexStringLower(await SHA256.HashDataAsync(temporary, cancellationToken));
            temporary.Position = 0;
            ModSource inner = new ZipModSource(dazip[(dazip.LastIndexOf('/') + 1)..], sha, temporary) { Download = outer.Download };
            return Result.Success((inner, new Budget(budget.Layers - 1, budget.Bytes - bytes)));
        }
        catch
        {
            await temporary.DisposeAsync();
            throw;
        }
    }

    private static Result<(ModSource Inner, Budget Left)> Refused(string message, string hint) =>
        Result.Failure<(ModSource Inner, Budget Left)>(new Error(DiagnosticCodes.ModImportInvalid, message, hint));

    /// <summary>What an import may still unwrap: how many more layers, and how many bytes in all.</summary>
    public readonly record struct Budget(int Layers, long Bytes);
}
