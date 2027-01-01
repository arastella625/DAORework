using System.IO.Abstractions;
using DAORework.Application.Common;
using DAORework.Infrastructure.Saves;
using Microsoft.Extensions.Options;
using Xunit;

namespace DAORework.Infrastructure.Tests.Saves;

/// <summary>The real lock on a real disk, in a temporary folder. The fault-injection gate checks that a killed process lets it go.</summary>
public sealed class FileSavesFolderLockTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "daorework-lock-" + Guid.NewGuid().ToString("N"));

    private string Saves => Path.Combine(_root, "Documents", "Characters");

    private string Data => Path.Combine(_root, "Data");

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void TryTake_IsForOneAtATime_AndForThatFolderOnly()
    {
        using (var first = Lock().TryTake(Saves))
        {
            Assert.NotNull(first);
            Assert.Null(Lock().TryTake(Saves));
            Assert.Null(Lock().TryTake(Saves.ToUpperInvariant() + Path.DirectorySeparatorChar));
            using var other = Lock().TryTake(Saves + " of another");
            Assert.NotNull(other);
        }

        using var again = Lock().TryTake(Saves);
        Assert.NotNull(again);
    }

    [Fact]
    public void TryTake_KeepsItsFileInDAOReworksFolder_AndNothingWithTheSaves()
    {
        Directory.CreateDirectory(Saves);

        using var held = Lock().TryTake(Saves);

        Assert.Empty(Directory.EnumerateFileSystemEntries(Saves));
        Assert.StartsWith(Path.Combine(Data, "locks"), Assert.Single(Directory.GetFiles(_root, "*", SearchOption.AllDirectories)), StringComparison.Ordinal);
    }

    [Fact]
    public void TryTake_WithNowhereToKeepIt_Throws_RatherThanSayingItsTaken()
    {
        Directory.CreateDirectory(_root);
        File.WriteAllText(Data, "a file where the folder should be");

        Assert.ThrowsAny<IOException>(() => Lock().TryTake(Saves));
    }

    private FileSavesFolderLock Lock() => new(new FileSystem(), Options.Create(new DaoReworkOptions { AppDataDirectory = Data }));
}
