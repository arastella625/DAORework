using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Apply;
using DAORework.Core.Profiles;
using DAORework.Core.Saves;
using DAORework.Infrastructure.Saves;
using DAORework.Infrastructure.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;
using static DAORework.Infrastructure.Tests.Saves.PutBackRig;

namespace DAORework.Infrastructure.Tests.Saves;

/// <summary>Two copies of DAORework on one saves folder (ADR-0068, amended): the second is refused in plain words, and changes nothing.</summary>
public sealed class SavesFolderBusyTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public async Task WhileSavesArePutBack_NothingElseCanStart_AndItEndsAsAgreed(int asked)
    {
        var meanwhile = new Meanwhile();
        using var rig = new PutBackRig(services => services.Replace(ServiceDescriptor.Singleton<IGameProcesses>(meanwhile)));
        var plan = (await rig.PlanAsync(await rig.PlayedOnAsync())).Value;
        var refused = new List<Error?>();
        meanwhile.Before(asked, async () =>
        {
            refused.Add((await rig.RecoverAsync(RecoveryChoice.RollBack)).Error);
            refused.Add((await rig.RecoverAsync(RecoveryChoice.Finish)).Error);
            refused.Add((await rig.TryBackUpAsync()).Error);
            refused.Add((await rig.RunAsync(plan)).Error);
            refused.Add((await rig.KeepAsync()).Error);
        });

        Assert.True((await rig.RunAsync(plan)).IsSuccess);

        Assert.Equal(5, refused.Count);
        Assert.All(refused, error => Assert.Equal(DiagnosticCodes.SavesBusy, error?.Code));
        Assert.Equal(new Dictionary<string, string> { [Quick] = "quick 1", [Slot1] = "slot 1", [Slot2] = "slot 2", [Slot9] = "slot 9" }, rig.Saves);
        Assert.Empty(rig.Lock.Taken);
    }

    [Fact]
    public async Task OneThatStopsJustBeforeTheFolderIsTaken_IsStillSeen_AndNoMixIsBackedUp()
    {
        using var rig = new PutBackRig();
        await rig.StopAfterAsync(1);
        var note = Path.Combine(rig.BackupsFolder, "put-back.json");
        var content = rig.FileSystem.File.ReadAllText(note);
        rig.FileSystem.File.Delete(note);
        rig.Lock.JustBefore = () => rig.FileSystem.File.WriteAllText(note, content);

        Assert.Equal(DiagnosticCodes.SavePutBackUnfinished, (await rig.TryBackUpAsync()).Error?.Code);
        Assert.Empty(rig.Lock.Taken);
    }

    [Fact]
    public async Task AnotherDocumentsFolderChosenJustBeforeTheFolderIsTaken_IsRefused_AsTheLockIsOnTheOldOne()
    {
        using var rig = new PutBackRig();
        rig.Play((Quick, "quick 1"));
        rig.Lock.JustBefore = () => rig.SaveProfile(System.IO.Abstractions.TestingHelpers.MockUnixSupport.Path(@"E:\Games\Dragon Age"));

        Assert.Equal(DiagnosticCodes.SavePutBackChanged, (await rig.TryBackUpAsync()).Error?.Code);
        Assert.Empty(rig.Lock.Taken);
    }

    [Fact]
    public async Task WhileOneThatStoppedIsSettled_ItCantBeSettledAgain()
    {
        using var rig = new PutBackRig();
        await rig.StopAfterAsync(1);
        using (rig.Lock.TryTake(Characters))
        {
            Assert.Equal(DiagnosticCodes.SavesBusy, (await rig.RecoverAsync(RecoveryChoice.Finish)).Error?.Code);
        }

        Assert.True((await rig.RecoverAsync(RecoveryChoice.Finish)).IsSuccess);
        Assert.Empty(rig.Lock.Taken);
    }

    [Fact]
    public async Task WhileABackupIsMade_NoPutBackCanStart()
    {
        var disk = new FakeSavesFolderLock();
        PutBackRig? rig = null;
        Error? refused = null;
        SavesPutBackPlan? plan = null;
        using var ownRig = new PutBackRig(services =>
        {
            services.Replace(ServiceDescriptor.Singleton<ISavesFolderLock>(disk));
            services.AddSingleton<ZipSaveBackupStore>();
            services.Replace(ServiceDescriptor.Singleton<ISaveBackupStore>(provider => new SlowStore(provider.GetRequiredService<ZipSaveBackupStore>(), async () =>
            {
                if (rig is not null && plan is not null)
                {
                    refused = (await rig.RunAsync(plan)).Error;
                }
            })));
        });
        rig = ownRig;
        plan = (await rig.PlanAsync(await rig.PlayedOnAsync())).Value;

        Assert.True((await rig.TryBackUpAsync()).IsSuccess);

        Assert.Equal(DiagnosticCodes.SavesBusy, refused?.Code);
        Assert.Equal("quick 2", rig.Saves[Quick]);
        Assert.Empty(disk.Taken);
    }

    [Fact]
    public async Task DAOReworksOwnFolderCantBeWritten_IsSaid_AndNothingIsDone()
    {
        using var rig = new PutBackRig(services => services.Replace(ServiceDescriptor.Singleton<ISavesFolderLock>(new DeniedLock())));
        rig.Play((Quick, "quick 1"));

        Assert.Equal(DiagnosticCodes.SavesUnreadable, (await rig.TryBackUpAsync()).Error?.Code);
    }

    /// <summary>The game is never open, and something else happens when it's asked about for the nth time.</summary>
    private sealed class Meanwhile : IGameProcesses
    {
        private int _left;
        private Func<Task>? _then;

        public void Before(int asked, Func<Task> then) => (_left, _then) = (asked, then);

        public bool IsGameRunning(RuntimeProfile profile)
        {
            if (_then is { } then && --_left == 0)
            {
                _then = null;
                Task.Run(then).GetAwaiter().GetResult();
            }

            return false;
        }
    }

    private sealed class DeniedLock : ISavesFolderLock
    {
        public IDisposable TryTake(string savesFolder) => throw new UnauthorizedAccessException("Denied.");
    }

    private sealed class SlowStore(ISaveBackupStore inner, Func<Task> meanwhile) : ISaveBackupStore
    {
        public async Task<Result<SaveBackup>> CreateAsync(string profileName, IReadOnlyList<SaveFile> files, SaveBackupManifest? putBack = null, CancellationToken cancellationToken = default)
        {
            await meanwhile();
            return await inner.CreateAsync(profileName, files, putBack, cancellationToken);
        }

        public Task<IReadOnlyList<SaveBackup>> ListAsync(string profileName, CancellationToken cancellationToken = default) => inner.ListAsync(profileName, cancellationToken);

        public Task DeleteAsync(SaveBackup backup, CancellationToken cancellationToken = default) => inner.DeleteAsync(backup, cancellationToken);

        public string FolderOf(string profileName) => inner.FolderOf(profileName);
    }
}
