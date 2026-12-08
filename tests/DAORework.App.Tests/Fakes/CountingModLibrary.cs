using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Mods.Library;

namespace DAORework.App.Tests.Fakes;

/// <summary>The real Library, counting how many times all of it is read (P2.6-47).</summary>
internal sealed class CountingModLibrary(IModLibrary library) : IModLibrary
{
    public int Reads { get; set; }

    public Task<IReadOnlyList<LibraryEntry>> ListAsync(CancellationToken cancellationToken = default)
    {
        Reads++;
        return library.ListAsync(cancellationToken);
    }

    public Task<Result<LibraryImport>> ImportAsync(string sourcePath, CancellationToken cancellationToken = default) =>
        library.ImportAsync(sourcePath, cancellationToken);

    public Task<Result<string>> ReadTextAsync(string modId, string relativePath, CancellationToken cancellationToken = default) =>
        library.ReadTextAsync(modId, relativePath, cancellationToken);

    public Task<Result<LibraryModFile>> StoreCombinedAsync(string fileName, string text, CancellationToken cancellationToken = default) =>
        library.StoreCombinedAsync(fileName, text, cancellationToken);
}
