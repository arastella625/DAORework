using DAORework.Infrastructure.KnownFolders;
using Xunit;

namespace DAORework.Infrastructure.Tests.KnownFolders;

public sealed class WindowsAnimationsTests
{
    [Fact]
    public void AreOn_ReadsWindowsWithoutFailing_AndIsOnWhereThereIsNoWindows()
    {
        // What Windows answers is the machine's own setting; that the call is declared right is what this can hold.
        var on = new WindowsAnimations().AreOn;

        Assert.True(on || OperatingSystem.IsWindows());
    }
}
