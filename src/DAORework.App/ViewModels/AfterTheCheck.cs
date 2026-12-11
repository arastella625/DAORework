namespace DAORework.App.ViewModels;

/// <summary>
/// Holds a change until the game's check has ended (ADR-0050 §1): Windows won't replace a file the check is reading.
/// Previewing a fix waits too, or the game's program, open in the check, looks as if the running game has it open.
/// </summary>
public static class AfterTheCheck
{
    /// <param name="check">Ends when no check is running.</param>
    /// <param name="change">What every change to mods runs through.</param>
    /// <param name="fixes">The fixes, previewed and applied.</param>
    /// <param name="programs">The mods that run inside the game, applied.</param>
    public static void Hold(Func<Task> check, ChangeInProgress change, FixChangeViewModel fixes, GameProgramChangeViewModel programs)
    {
        ArgumentNullException.ThrowIfNull(change);
        ArgumentNullException.ThrowIfNull(fixes);
        ArgumentNullException.ThrowIfNull(programs);
        change.BeforeWorkAsync = check;
        programs.BeforeChangeAsync = check;

        var paint = fixes.BeforeWorkAsync;
        fixes.BeforeWorkAsync = async () =>
        {
            await (paint?.Invoke() ?? Task.CompletedTask);
            await check();
        };
    }
}
