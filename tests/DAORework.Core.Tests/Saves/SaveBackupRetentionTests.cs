using DAORework.Core.Diagnostics;
using DAORework.Core.Saves;
using Xunit;

namespace DAORework.Core.Tests.Saves;

public sealed class SaveBackupRetentionTests
{
    private static readonly Dictionary<string, string> _noPutBacks = [];
    private static readonly DateTimeOffset _start = new(2026, 9, 1, 0, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(SaveBackupRetention.MaximumKeepLatest + 1)]
    public void Create_OutOfRange_Fails(int keepLatest)
    {
        Assert.Equal(DiagnosticCodes.SaveBackupRetentionInvalid, SaveBackupRetention.Create(keepLatest).Error!.Code);
    }

    [Fact]
    public void Expired_KeepsTheNewestRegardlessOfInputOrder()
    {
        var backups = Enumerable.Range(0, 5).Select(day => new SaveBackup($"b{day}.zip", _start.AddDays(day), 1)).Reverse().Skip(1).Append(new SaveBackup("b4.zip", _start.AddDays(4), 1)).ToList();

        var expired = SaveBackupRetention.Create(2).Value.Expired(backups, _noPutBacks);

        Assert.Equal(["b2.zip", "b1.zip", "b0.zip"], expired.Select(b => b.Path));
    }

    [Fact]
    public void Expired_FewerThanTheLimit_DeletesNothing()
    {
        Assert.Empty(SaveBackupRetention.Default.Expired([new SaveBackup("a.zip", _start, 1)], _noPutBacks));
    }

    [Fact]
    public void Expired_KeepsTheNewestOfEachKind_SoABackupTakenBeforeAPutBackIsntPushedOut()
    {
        var before = new[] { Made(0, SaveBackupKind.BeforePutBack), Made(1, SaveBackupKind.BeforePutBack) };
        var ordinary = new[] { Made(2, SaveBackupKind.Ordinary), Made(3, SaveBackupKind.Ordinary) };

        var expired = SaveBackupRetention.Create(1).Value.Expired([.. before, .. ordinary], _noPutBacks);

        Assert.Equal([before[0], ordinary[0]], expired);
    }

    [Fact]
    public void Expired_KeepsWhatAKeptPutBackIsUndoneFrom_HoweverOld_AndLetsItGoWithIt()
    {
        var oldest = Made(0, SaveBackupKind.Ordinary);
        var undone = Made(2, SaveBackupKind.BeforePutBack); // Taken before the oldest was put back, then put back itself.
        var newest = Made(3, SaveBackupKind.BeforePutBack);
        SaveBackup[] all = [oldest, Made(1, SaveBackupKind.Ordinary), undone, newest, Made(4, SaveBackupKind.Ordinary)];
        var from = new Dictionary<string, string> { [newest.FileName] = undone.FileName, [undone.FileName] = oldest.FileName };

        Assert.Equal([all[1]], SaveBackupRetention.Create(1).Value.Expired(all, from));

        var later = Made(5, SaveBackupKind.BeforePutBack);
        Assert.Equal([newest, undone, all[1], oldest], SaveBackupRetention.Create(1).Value.Expired([later, .. all], from));
    }

    private static SaveBackup Made(int day, SaveBackupKind kind) => new(SaveBackupNames.For(_start.AddDays(day), "ab12", kind), _start.AddDays(day), 1);
}
