using System.ComponentModel;
using Spectre.Console;
using Spectre.Console.Cli;

namespace DAORework.Cli.Commands.Saves;

public sealed class SavesRecoverSettings : CommandSettings
{
    [CommandOption("-p|--profile <PROFILE>")]
    [Description("The profile whose saves were being put back (default: Default).")]
    public string Profile { get; init; } = "Default";

    [CommandOption("--finish")]
    [Description("Finish putting the saves back.")]
    public bool Finish { get; init; }

    [CommandOption("--rollback")]
    [Description("Put back the saves you had before.")]
    public bool RollBack { get; init; }

    [CommandOption("--keep")]
    [Description("Keep your saves as they are now, for when it can't be finished or taken back.")]
    public bool Keep { get; init; }

    public override ValidationResult Validate() =>
        new[] { Finish, RollBack, Keep }.Count(chosen => chosen) == 1 ? ValidationResult.Success() : ValidationResult.Error("Choose exactly one of --finish, --rollback or --keep.");
}
