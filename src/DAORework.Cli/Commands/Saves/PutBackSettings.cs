using System.ComponentModel;
using Spectre.Console.Cli;

namespace DAORework.Cli.Commands.Saves;

public sealed class PutBackSettings : CommandSettings
{
    [CommandArgument(0, "<BACKUP-FILE>")]
    [Description("The backup's file name, as saves list shows it.")]
    public string BackupFile { get; init; } = string.Empty;

    [CommandOption("-p|--profile <PROFILE>")]
    [Description("The profile whose saves to put back (default: Default).")]
    public string Profile { get; init; } = "Default";

    [CommandOption("--dry-run")]
    [Description("Show what would happen and change nothing.")]
    public bool DryRun { get; init; }

    [CommandOption("-y|--yes")]
    [Description("Put them back without asking. Needed when the console cannot ask, as in scripts.")]
    public bool Yes { get; init; }
}
