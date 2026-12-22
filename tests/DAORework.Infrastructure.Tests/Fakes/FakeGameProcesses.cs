using DAORework.Application.Abstractions;
using DAORework.Core.Profiles;

namespace DAORework.Infrastructure.Tests.Fakes;

/// <summary>A game that is closed, open, or opened after it has been asked about a number of times, as when a player starts it part way.</summary>
internal sealed class FakeGameProcesses : IGameProcesses
{
    /// <summary>Gets or sets how many more times it is found closed; null for always.</summary>
    public int? ClosedFor { get; set; }

    public bool IsGameRunning(RuntimeProfile profile) => ClosedFor is { } left && (ClosedFor = left - 1) < 0;
}
