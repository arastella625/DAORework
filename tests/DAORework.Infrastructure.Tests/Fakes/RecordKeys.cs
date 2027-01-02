using System.IO.Abstractions;
using DAORework.Application.Common;
using DAORework.Infrastructure.Mods;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DAORework.Infrastructure.Tests.Fakes;

/// <summary>The stores' names for folders, over a test's own file system.</summary>
internal static class RecordKeys
{
    public static FolderRecordKeys Over(IFileSystem fileSystem, IOptions<DaoReworkOptions> options) =>
        new(fileSystem, options, NullLogger<FolderRecordKeys>.Instance);
}
