using DAORework.Application.Abstractions;
using DAORework.Core.Profiles;

namespace DAORework.FaultInjection.Tests.Host;

/// <summary>The gate's game, never open (ADR-0068): whoever runs these tests may be playing.</summary>
internal sealed class ClosedGame : IGameProcesses
{
    public bool IsGameRunning(RuntimeProfile profile) => false;
}
