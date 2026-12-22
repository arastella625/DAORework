using System.IO.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Saves;

namespace DAORework.Application.Saves;

/// <summary>
/// What a put-back would stop at every time it was tried: a program where a save goes, a folder that leads somewhere else,
/// a read-only save. Found while planning, so it's refused before anything is written rather than part way.
/// </summary>
internal static class PutBackObstacles
{
    public static Error? In(IFileSystem fileSystem, string characters, SavesPutBackPlan plan, IReadOnlyList<SaveFile> programs)
    {
        var notSaves = programs.Select(file => file.RelativePath.Replace(Path.DirectorySeparatorChar, '/')).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (plan.Writes.FirstOrDefault(file => notSaves.Contains(file.Path)) is { } program)
        {
            return PutBackErrors.InTheWay($"{NameOf(program.Path)} in your saves is a program, not a save.", "Move it out of your saves folder, then try again.", program.Path);
        }

        foreach (var (path, isThere) in plan.Writes.Select(file => (file.Path, file.ReplacesSha256 is not null)).Concat(plan.Removals.Select(file => (file.Path, true))))
        {
            var full = Path.Combine(characters, path.Replace('/', Path.DirectorySeparatorChar));
            if (SaveFolderLinks.OnTheWay(fileSystem, characters, full) is { } link)
            {
                return PutBackErrors.InTheWay($"the folder {NameOf(link)} in your saves leads somewhere else.", "Move the real folder there, then try again.", link);
            }

            if (isThere && fileSystem.File.GetAttributes(full).HasFlag(FileAttributes.ReadOnly))
            {
                return PutBackErrors.InTheWay($"{SavePlace.Of(path).Said} is read-only.", "Turn off Read-only in the file's Properties, then try again.", path);
            }
        }

        return null;
    }

    private static string NameOf(string path) => path[(path.LastIndexOfAny(['/', '\\']) + 1)..];
}
