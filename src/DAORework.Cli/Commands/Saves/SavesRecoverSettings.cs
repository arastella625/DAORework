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

    public override ValidationResult Validate() =>
        Finish == RollBack ? ValidationResult.Error("Choose exactly one of --finish or --rollback.") : ValidationResult.Success();
}
