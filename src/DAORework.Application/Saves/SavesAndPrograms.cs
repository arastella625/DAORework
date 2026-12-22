using System.IO.Abstractions;
using DAORework.Core.Mods.Safety;
using DAORework.Core.Saves;

namespace DAORework.Application.Saves;

/// <summary>
/// Tells the saves in a <c>Characters</c> folder from programs and shortcuts left among them, by name or by first bytes. A
/// backup with a program in it can never be put back (ADR-0068 §1), so none goes into one. Only reads.
/// </summary>
internal static class SavesAndPrograms
{
    private const int HeaderBytes = 2;

    public static async Task<(List<SaveFile> Saves, List<SaveFile> Programs)> SplitAsync(IFileSystem fileSystem, IReadOnlyList<SaveFile> files, CancellationToken cancellationToken)
    {
        var (saves, programs) = (new List<SaveFile>(), new List<SaveFile>());
        foreach (var file in files)
        {
            var isProgram = ProgramFiles.IsProgram(file.RelativePath) || await HasProgramHeaderAsync(fileSystem, file.SourcePath, cancellationToken);
            (isProgram ? programs : saves).Add(file);
        }

        return (saves, programs);
    }

    // Shared for writing too: the game may have it open.
    private static async Task<bool> HasProgramHeaderAsync(IFileSystem fileSystem, string path, CancellationToken cancellationToken)
    {
        await using var input = fileSystem.FileStream.New(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var start = new byte[HeaderBytes];
        var read = await input.ReadAtLeastAsync(start, HeaderBytes, throwOnEndOfStream: false, cancellationToken);
        return ProgramFiles.HasExecutableHeader(start.AsSpan(0, read));
    }
}
