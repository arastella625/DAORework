using System.IO.Abstractions;
using System.Security.Cryptography;
using System.Text;
using DAORework.Application.Abstractions;
using DAORework.Application.Common;
using Microsoft.Extensions.Options;

namespace DAORework.Infrastructure.Saves;

/// <summary>
/// The lock on a saves folder as an empty file held open in DAORework's own <c>locks</c> folder (ADR-0068, amended). Holding
/// it open is the lock: the system closes it when the process ends, however it ends, so one left behind locks nothing.
/// </summary>
public sealed class FileSavesFolderLock(IFileSystem fileSystem, IOptions<DaoReworkOptions> options) : ISavesFolderLock
{
    private const int NameLength = 32;

    public IDisposable? TryTake(string savesFolder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(savesFolder);
        var folder = options.Value.LocksDirectory;
        var key = fileSystem.Path.TrimEndingDirectorySeparator(savesFolder).ToUpperInvariant(); // Windows' own rule for two names.
        var path = fileSystem.Path.Combine(folder, $"saves-{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key)))[..NameLength]}.lock");
        fileSystem.Directory.CreateDirectory(folder);
        try
        {
            return fileSystem.FileStream.New(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException) when (fileSystem.File.Exists(path))
        {
            return null; // Someone has it open.
        }
    }
}
