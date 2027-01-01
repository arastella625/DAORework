using DAORework.Infrastructure.KnownFolders;
using Xunit;

namespace DAORework.Infrastructure.Tests.KnownFolders;

public sealed class WindowsAnimationsTests
{
    [Fact]
    public void AreOn_IsWindowsAnswer_OrOnWhereThereIsNoWindows()
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.True(new WindowsAnimations().AreOn);
            return;
        }

        Assert.True(WindowsAnimations.TryRead(out var on), "Windows refused the question, so the code or the call is wrong.");
        Assert.Equal(on, new WindowsAnimations().AreOn);
    }
}
