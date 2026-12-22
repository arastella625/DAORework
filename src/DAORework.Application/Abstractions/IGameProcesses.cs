using DAORework.Core.Profiles;

namespace DAORework.Application.Abstractions;

/// <summary>Whether the game is open (ADR-0068 §1): it writes saves while it runs, so none are put back meanwhile.</summary>
public interface IGameProcesses
{
    bool IsGameRunning(RuntimeProfile profile);
}
