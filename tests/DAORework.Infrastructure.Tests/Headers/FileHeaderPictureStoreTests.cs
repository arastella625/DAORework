using System.IO.Abstractions;
using DAORework.Application.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Headers;
using DAORework.Infrastructure.Headers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;
using static DAORework.Infrastructure.Tests.Headers.AsepriteBuilder;

namespace DAORework.Infrastructure.Tests.Headers;

/// <summary>Keeping the header's picture (ADR-0065 §2), in a real temp folder.</summary>
public sealed class FileHeaderPictureStoreTests : IDisposable
{
    private static readonly byte[] _picture = new AsepriteBuilder(3, 1).Frame(100, Layer("a")).Build();

    private readonly DaoReworkOptions _options = new() { AppDataDirectory = Path.Combine(Path.GetTempPath(), "DAORework.Tests", Guid.NewGuid().ToString("N")) };
    private readonly Lines _log = new();

    public FileHeaderPictureStoreTests() => Directory.CreateDirectory(_options.AppDataDirectory);

    public void Dispose() => Directory.Delete(_options.AppDataDirectory, recursive: true);

    [Fact]
    public async Task Keep_CopiesTheFileAsItIs_AndLoadReadsTheCopy_WithTheOriginalGone()
    {
        var source = Write("boat.aseprite", _picture);

        var kept = await Store().KeepAsync(source);
        Assert.Equal(_picture, File.ReadAllBytes(source));
        File.Delete(source);

        Assert.Equal(3, kept.Value.Width);
        Assert.Equal(_picture, File.ReadAllBytes(_options.HeaderPictureFile));
        Assert.Equal(3, (await Store().LoadAsync()).Value.Width);
    }

    [Fact]
    public async Task APictureThatCantBeUsed_LeavesTheOneBefore()
    {
        await Store().KeepAsync(_picture);

        var large = await Store().KeepAsync(Write("large.png", new byte[HeaderPicture.MaxBytes + 1000]));
        var broken = await Store().KeepAsync(Write("broken.gif", [1, 2, 3]));

        Assert.Equal((DiagnosticCodes.HeaderPictureTooLarge, DiagnosticCodes.HeaderPictureUnreadable), (large.Error!.Code, broken.Error!.Code));
        Assert.Equal(_picture, File.ReadAllBytes(_options.HeaderPictureFile));
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(_options.HeaderPictureFile)!)); // Nothing half-written beside it.
    }

    [Fact]
    public async Task AFileThatCantBeOpened_SaysSo_AndNeitherMessageNorLogNamesIt()
    {
        var missing = await Store().KeepAsync(Path.Combine(_options.AppDataDirectory, "secret-name.gif"));
        var none = await Store().LoadAsync();

        Assert.All([missing.Error!, none.Error!], error => Assert.Equal(DiagnosticCodes.HeaderPictureUnreadable, error.Code));
        Assert.Equal(2, _log.Written.Count);
        Assert.All([.. _log.Written, missing.Error!.Message, missing.Error.Recommendation!], line => Assert.DoesNotContain("secret-name", line, StringComparison.Ordinal));
    }

    [Fact]
    public async Task SaveCopy_WritesTheBytes_OverAnOlderFile_OrSaysItCouldnt()
    {
        var path = Write("mine.aseprite", [0]);
        Assert.True((await Store().SaveCopyAsync(_picture, path)).IsSuccess);
        Assert.Equal(_picture, File.ReadAllBytes(path));

        var folder = Directory.CreateDirectory(Path.Combine(_options.AppDataDirectory, "a-folder")).FullName;
        Assert.Equal(DiagnosticCodes.HeaderStarterNotSaved, (await Store().SaveCopyAsync(_picture, folder)).Error?.Code);
    }

    private string Write(string name, byte[] bytes)
    {
        var path = Path.Combine(_options.AppDataDirectory, name);
        File.WriteAllBytes(path, bytes);
        return path;
    }

    private FileHeaderPictureStore Store() => new(new FileSystem(), Options.Create(_options), _log);

    private sealed class Lines : ILogger<FileHeaderPictureStore>
    {
        public List<string> Written { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Written.Add($"{formatter(state, exception)} {exception}");
    }
}
