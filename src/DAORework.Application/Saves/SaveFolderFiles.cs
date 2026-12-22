using System.IO.Abstractions;
using DAORework.Core.Saves;

namespace DAORework.Application.Saves;

/// <summary>Every file under a <c>Characters</c> folder, in one order: what a backup copies, and what a put-back compares with. Only reads.</summary>
internal static class SaveFolderFiles
{
    public static List<SaveFile> In(IFileSystem fileSystem, string characters) =>
        !fileSystem.Directory.Exists(characters)
            ? []
            : fileSystem.Directory.EnumerateFiles(characters, "*", SearchOption.AllDirectories)
                .Select(path => new SaveFile(path, Path.GetRelativePath(characters, path), fileSystem.FileInfo.New(path).Length))
                .OrderBy(file => file.RelativePath, StringComparer.OrdinalIgnoreCase)
                .ToList();
}
