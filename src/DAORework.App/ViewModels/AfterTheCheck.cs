namespace DAORework.App.ViewModels;

/// <summary>
/// Holds a change until the game's check has ended (ADR-0050 §1): Windows won't replace a file the check is reading.
/// Previewing a change to the game folder waits too, or a file the check has open looks like one the running game has.
/// </summary>
public static class AfterTheCheck
{
    /// <param name="check">Ends when no check is running.</param>
    /// <param name="change">What every change to mods runs through.</param>
    /// <param name="fixes">The fixes, previewed and applied.</param>
    /// <param name="mods">What previews a mod that runs inside the game.</param>
    public static void Hold(Func<Task> check, ChangeInProgress change, FixChangeViewModel fixes, ModActivationViewModel mods)
    {
        ArgumentNullException.ThrowIfNull(change);
        ArgumentNullException.ThrowIfNull(fixes);
        ArgumentNullException.ThrowIfNull(mods);
        change.BeforeWorkAsync = check;

        var paint = fixes.BeforeWorkAsync;
        fixes.BeforeWorkAsync = async () =>
        {
            await (paint?.Invoke() ?? Task.CompletedTask);
            await check();
        };

        var preview = mods.ProgramChangeAsync;
        mods.ProgramChangeAsync = async (kind, mod, token) =>
        {
            await check();
            await (preview?.Invoke(kind, mod, token) ?? Task.CompletedTask);
        };
    }
}
