using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using DAORework.Application.Common;
using DAORework.Infrastructure.Mods;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DAORework.Infrastructure.Tests.Fakes;

/// <summary>The remembered hashes as one start of DAORework has them: a second one over the same file system is the next start.</summary>
internal static class HashMemory
{
    public static readonly string File = MockUnixSupport.Path(@"C:\AppData\DAORework\file-checks.json");

    public static RememberedHashes Start(IFileSystem fileSystem, TimeProvider clock, ILogger<SavedHashes>? logger = null) =>
        new(fileSystem, clock, new SavedHashes(
            fileSystem,
            Options.Create(new DaoReworkOptions { AppDataDirectory = Path.GetDirectoryName(File)! }),
            logger ?? NullLogger<SavedHashes>.Instance));
}
