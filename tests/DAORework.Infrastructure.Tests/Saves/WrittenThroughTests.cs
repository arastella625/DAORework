using System.IO.Abstractions;
using DAORework.Core.Saves;
using DAORework.Infrastructure.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace DAORework.Infrastructure.Tests.Saves;

/// <summary>
/// A power cut keeps a rename and can lose the bytes of what was renamed, so each file is on the disk itself before it takes a
/// name that matters, and the backup and the note before the first save. The crash gate can't see this: a killed process
/// loses no bytes. A real power cut isn't tried anywhere.
/// </summary>
public sealed class WrittenThroughTests
{
    private const string Unfinished = SaveBackupEntryRules.UnfinishedSuffix;

    [Fact]
    public async Task PutBack_WritesTheBackupThenTheNoteThenEachSave_ThroughToTheDisk_BeforeItsMove()
    {
        OrderedDisk? disk = null;
        using var rig = new PutBackRig(services =>
        {
            disk = new OrderedDisk(services.Select(service => service.ImplementationInstance).OfType<IFileSystem>().Single());
            services.Replace(ServiceDescriptor.Singleton<IFileSystem>(disk));
        });
        var plan = (await rig.PlanAsync(await rig.PlayedOnAsync())).Value;
        Assert.NotNull(disk);
        disk.Did.Clear();

        Assert.True((await rig.RunAsync(plan)).IsSuccess);

        var before = (await rig.HistoryAsync()).Changes[0].BeforeFile + ".tmp";
        string[] files = [before, "put-back.json.tmp", $"QuickSave.das{Unfinished}", $"Slot_1.das{Unfinished}", $"Slot_2.das{Unfinished}"];
        Assert.Equal(files.SelectMany(file => new[] { $"flush {file}", $"move {file}" }), disk.Did);
    }
}
