using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Saves;

namespace DAORework.Application.Tests.Fakes;

/// <summary>A backup open to read, that holds only what its hashes say.</summary>
internal sealed class FakeOpenBackup(params (string Path, string Sha256)[] files) : IOpenSaveBackup, ISaveBackupReader
{
    public string FileName => "a.zip";

    public DateTimeOffset MadeAtUtc => DateTimeOffset.UnixEpoch;

    public SaveBackupManifest Manifest { get; } = new();

    public IReadOnlyList<SaveBackupEntry> Entries => [];

    public Task<Result<IOpenSaveBackup>> OpenAsync(string profileName, string fileName, CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Success<IOpenSaveBackup>(this));

    public Task<Result<IReadOnlyDictionary<string, string>>> HashAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Success<IReadOnlyDictionary<string, string>>(files.ToDictionary(file => file.Path, file => file.Sha256)));

    public Stream Open(SaveBackupEntry entry) => throw new NotSupportedException();

    public void Dispose()
    {
    }
}
