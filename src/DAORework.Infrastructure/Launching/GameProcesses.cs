using System.Diagnostics;
using DAORework.Application.Abstractions;
using DAORework.Core.Launching;
using DAORework.Core.Profiles;

namespace DAORework.Infrastructure.Launching;

/// <summary>Asks the system which programs are running (ADR-0068 §1). Only their names are read, never the programs.</summary>
public sealed class GameProcesses : IGameProcesses
{
    public bool IsGameRunning(RuntimeProfile profile) => GameProcessNames.AnyIsTheGame(Running(), profile);

    private static List<string> Running()
    {
        var names = new List<string>();
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                try
                {
                    names.Add(process.ProcessName);
                }
                catch (InvalidOperationException)
                {
                    continue; // It ended while the list was read, so it isn't running.
                }
            }
        }

        return names;
    }
}
