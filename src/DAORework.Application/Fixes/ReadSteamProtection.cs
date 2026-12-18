using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Formats;

namespace DAORework.Application.Fixes;

/// <summary>
/// Whether the game's program in an install folder is Steam's protected copy (ADR-0023), which the 4 GB patch is never
/// applied to, so Fixes can say so before anything is pressed (ADR-0066 §3, M4). A program that can't be read fails, and
/// the patch's own plan then says why.
/// </summary>
public sealed class ReadSteamProtection
{
    private readonly IInstallFiles _files;

    public ReadSteamProtection(IInstallFiles files)
    {
        _files = files;
    }

    public async Task<Result<bool>> ExecuteAsync(string installDirectory, CancellationToken cancellationToken = default) =>
        (await _files.ReadAsync(installDirectory, LargeAddressAwareFix.ExecutablePath, cancellationToken)).TryGetValue(out var program, out var error)
            ? Result.Success(SteamStub.IsProtected(program))
            : Result.Failure<bool>(error);
}
