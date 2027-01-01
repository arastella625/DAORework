using System.IO.Abstractions.TestingHelpers;
using DAORework.Infrastructure.Saves;
using Xunit;

namespace DAORework.Infrastructure.Tests.Saves;

public sealed class DriveSpaceTests
{
    [Fact]
    public void FreeAt_AFolderReachedThroughAJunction_AsksTheDriveItLeadsTo()
    {
        if (!OperatingSystem.IsWindows())
        {
            return; // Two drives by letter.
        }

        var disk = new MockFileSystem();
        disk.AddDrive("C:", new MockDriveData { AvailableFreeSpace = 10 });
        disk.AddDrive("D:", new MockDriveData { AvailableFreeSpace = 5000 });
        disk.AddDirectory(@"D:\BioWare\Dragon Age");
        disk.AddDirectory(@"C:\Users\Me\Documents\BioWare");
        disk.Directory.CreateSymbolicLink(@"C:\Users\Me\Documents\BioWare\Dragon Age", @"D:\BioWare\Dragon Age");

        Assert.Equal(5000, new DriveSpace(disk).FreeAt(@"C:\Users\Me\Documents\BioWare\Dragon Age\Characters"));
        Assert.Equal(10, new DriveSpace(disk).FreeAt(@"C:\Users\Me\Documents\Not there yet"));
    }

    [Fact]
    public void FreeAt_OnThisMachine_SaysSomething()
    {
        Assert.True(new DriveSpace(new System.IO.Abstractions.FileSystem()).FreeAt(Path.Combine(Path.GetTempPath(), "not", "there")) > 0);
    }

    [Fact]
    public void FreeAt_ANetworkFolder_DoesntSay_RatherThanFail()
    {
        if (!OperatingSystem.IsWindows())
        {
            return; // A network path, as Windows writes one.
        }

        Assert.Null(new DriveSpace(new MockFileSystem()).FreeAt(@"\\server\share\Dragon Age"));
    }
}
