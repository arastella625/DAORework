using System.ComponentModel;
using Spectre.Console.Cli;

namespace DAORework.Cli.Commands.Mods;

/// <summary>
/// <c>mods activate</c>'s settings: a mod change, the mods that run inside the game the player says yes to (ADR-0033 §3),
/// and the options picked for mods that come with them (ADR-0053).
/// </summary>
public sealed class ModActivateSettings : ModChangeSettings
{
    [CommandOption("--allow-programs <MOD_ID>")]
    [Description("Say you trust a mod that runs its own program inside the game, naming it. --yes doesn't cover these.")]
    public string[] AllowPrograms { get; init; } = [];

    [CommandOption("--option <PICK>")]
    [Description("Pick an option of a mod that comes with options, as CHOICE=OPTION, or MOD_ID:CHOICE=OPTION. Once for each choice.")]
    public string[] Options { get; init; } = [];
}
