using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Formats;

namespace DAORework.Application.Fixes;

/// <summary>
/// What Fixes' 4 GB card needs to know about the game's program before anything is pressed (ADR-0066 §3, M4): whether
/// it's Steam's protected copy, which the patch is never applied to (ADR-0023), and whether its 4 GB flag is set, by
/// DAORework or another tool. A program that can't be read fails, and the patch's own plan then says why.
/// </summary>
public sealed class ReadGameProgramState
{
    private readonly IInstallFiles _files;

    public ReadGameProgramState(IInstallFiles files)
    {
        _files = files;
    }

    public async Task<Result<GameProgramState>> ExecuteAsync(string installDirectory, CancellationToken cancellationToken = default)
    {
        if (!(await _files.ReadAsync(installDirectory, LargeAddressAwareFix.ExecutablePath, cancellationToken)).TryGetValue(out var program, out var error)
            || !PortableExecutable.IsLargeAddressAware(program).TryGetValue(out var flag, out error))
        {
            return Result.Failure<GameProgramState>(error);
        }

        return Result.Success(new GameProgramState(SteamStub.IsProtected(program), flag));
    }
}
