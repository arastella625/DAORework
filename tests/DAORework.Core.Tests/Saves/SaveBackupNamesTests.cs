using DAORework.Core.Saves;
using Xunit;

namespace DAORework.Core.Tests.Saves;

public sealed class SaveBackupNamesTests
{
    private static readonly DateTimeOffset _made = new(2026, 9, 1, 18, 5, 0, 250, TimeSpan.Zero);

    [Theory]
    [InlineData(SaveBackupKind.Ordinary, "20260901-180500-250-ab12.zip")]
    [InlineData(SaveBackupKind.BeforePutBack, "20260901-180500-250-ab12-before.zip")]
    public void For_EachKind_ReadsBackAsTheSameTimeAndKind(SaveBackupKind kind, string expected)
    {
        var name = SaveBackupNames.For(_made, "ab12", kind);

        Assert.Equal(expected, name);
        Assert.Equal(kind, SaveBackupNames.KindOf(name));
        Assert.Equal(_made, SaveBackupNames.MadeAt(name));
    }

    [Fact]
    public void For_ATimeInAnotherZone_IsNamedInUtc()
    {
        Assert.StartsWith("20260901-180500-250", SaveBackupNames.For(_made.ToOffset(TimeSpan.FromHours(-5)), "ab12", SaveBackupKind.Ordinary), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("notes.zip")]
    [InlineData("20260901-180500-250")]
    [InlineData("20260901-180500-250-ab12.zip.tmp")]
    [InlineData("../20260901-180500-250-ab12.zip")]
    [InlineData("20260901-180500-250-/../x.zip")]
    [InlineData(@"20260901-180500-250-\x.zip")]
    [InlineData("20260901-180500-250-..zip")]
    [InlineData("20260901-180500-250-ab12:hidden.zip")]
    [InlineData(@"C:\20260901-180500-250-ab12.zip")]
    public void MadeAt_AnythingButAPlainBackupName_IsNull(string? name)
    {
        Assert.Null(SaveBackupNames.MadeAt(name));
    }
}
