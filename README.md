# DAORework

DAORework is a launcher, diagnostics tool and mod/profile manager for Dragon Age: Origins,
with a long-term experimental runtime research track. It is a community project and is not
affiliated with BioWare or Electronic Arts.

This project does **not** include Dragon Age: Origins assets, BioWare/EA code, game content or
community mod content. You must own and install the game separately; DAORework only reads files
already on your machine. See [docs/LEGAL_BOUNDARIES.md](docs/LEGAL_BOUNDARIES.md).

## Download

**A new version may be held on Nexus for a day or two.** DAORework contains programs, so Nexus staff check each new
upload by hand before it can be downloaded there. The same zip is on the Releases page straight away, and you can check
it as below.

Windows builds are on the [Releases page](https://github.com/arastella625/DAORework/releases) and on
[Nexus Mods](https://www.nexusmods.com/dragonage/mods/7083), and the project
website, <https://daorework.dilly-world.net/>, lists each release's checksum. Unzip anywhere and run
`DAORework.exe` for the window or `dao.exe` for the command line; both are self-contained, so no .NET install is
needed. Profiles, the mod library, reports and backups go to `%LOCALAPPDATA%\DAORework`. Your game and Documents
folders change only when you turn on a mod or a fix, always after showing a preview and taking a backup, so every
change can be undone.

From 0.3.1, `DAORework.exe` and `dao.exe` are code-signed: right-click > Properties > Digital Signatures shows the
publisher. A new publisher still builds up reputation with Windows SmartScreen, so it may warn on the first releases
(**More info**, then **Run anyway**). Every release can also be checked two ways:

- **Checksum:** compare `Get-FileHash DAORework-<version>-win-x64.zip` in PowerShell with the release's `.sha256` file.
- **Build attestation:** `gh attestation verify DAORework-<version>-win-x64.zip --repo arastella625/DAORework`
  proves the zip was built by this repository's release workflow from a published commit, untouched since (the same
  works for `DAORework.exe` and `dao.exe`).

**What's on `main` but not released yet** is in [CHANGELOG.md](CHANGELOG.md) under *Unreleased*.

## What it does

![Home in the new window: one next step, the last change with Undo, and what is worth a look](docs/screenshots/readme/01-next-steps.png)

- **Shows what each mod gave you.** A hair, face or colour mod says *Adds 12 hairstyles*, and each mod has its own
  page, *About this mod*, with the pictures and words it came with, or a banner when it came with none, and every
  hairstyle, face and colour it adds, by name and who it's for. Mods show as a list or as cards.
- **Walks you to your first game with mods.** One button finds your game, and a short guide on Home takes you on from
  there: add mods, turn them on, play.
- **Feels like part of the game.** Four looks, with art made for DAORework, and small moments that move. *Motion*
  in Settings turns those off, and *Korcari* is plain, with no pictures.
- **Takes over the mods you already installed by hand**, in `override` and `AddIns`, without reinstalling them.
  Official DLC is never touched.
- **Moves your mods over from Vortex.** *Move from Vortex* takes you through it a step at a time: copy them, purge in
  Vortex, then turn them on in the same order. It has only been run on simulated Vortex records so far, and doesn't
  cover add-ins Vortex placed yet.
- **Helps when something goes wrong.** On Fixes, *Find the problem mod* turns off half your mods each round; you play,
  say whether the problem is still there, and in a few rounds one mod is left. Everything goes back at the end. *Since
  your game last worked* shows what's new since your last game with other mods, and takes you back to them.
- **Keeps one copy of each mod.** Adding a mod looks first: if it looks like something already in your game, you're
  offered *Manage it* instead of a second copy. *Keep one of each* clears the copies a library builds up, into the
  Recycle Bin, and *Remove from Library* takes out any mod you no longer want.
- **Asks which version you want** when a mod comes with options, such as a texture in two strengths, and puts only
  that one in your game. *Change options* on its page picks another later.
- **Picks up new downloads, if you turn it on.** When you come back from your browser, *Add mods*
  lists the mods you downloaded, each ticked if it's new to you. Nothing is added without a click.
- **Installs mods safely.** Import a `.dazip`, `.zip`, `.7z` or `.rar` (or drop it on the window). Activating shows
  exactly what will be copied, replaced or removed first, takes a backup, and can be rolled back. Backups reuse the
  files your Library already has, so they don't fill your drive.
- **Shows which add-in wins** when two ship a file of the same name, and each add-in's Priority, the game's own order
  for them.
- **Shows conflicts,** most serious first: files that could break quests before those that only change how things
  look. For every file two mods share, whose copy the game uses, and lets you reorder them. Files
  inside `.erf` archives are compared too, though there DAORework can't tell which copy the game uses.
- **Checks every mod.** Your own antivirus scans every mod before it is kept, and a download that differs from the known
  official one is pointed out. Programs inside an ordinary mod are named and left out. A mod that runs inside the
  game, such as DAO Lib, goes into your game folder only after you say you trust it, and is scanned again first. Its preview
  warns when something it needs is missing, such as the 4 GB patch.
- **Installs DXVK** from a release you download, and **the 4 GB patch on copies that allow it** (GOG, EA App).
  Steam's own `daorigins.exe` is protected, and Steam will not start it once patched, so DAORework leaves the Steam
  copy alone and tells you if it was patched before. It notices when Steam's Verify integrity has undone a fix.
- **Diagnoses your install** and suggests next steps, each with its button, including when your mods are in a
  documents folder the game doesn't read.
- **Backs up your saves**, puts them back when you ask, with *Undo*, and launches the game.

Nothing is downloaded and nothing is sent anywhere: DAORework only works with files already on your computer.

## Status

Phases 1 and 2 of the [roadmap](docs/ROADMAP.md) are done. Phase 1 (companion v1, release 0.1.0) is read-only: the
window, install and documents detection, the full diagnostic rule set, support bundles, save backups and the
known-items catalog. Phase 2 (mod manager, release 0.2.0) writes, always behind a plan, a backup and rollback: a mod
library, mod activation, and DXVK and the 4 GB patch (since 0.3.0, not on Steam's protected copy) as managed
fixes, with a test suite that kills DAORework at
every write and proves each change still ends fully before or fully after. Both are verified on a real Steam
install, and a player has run them on a GOG one; EA App installs still need a real run
([#5](https://github.com/arastella625/DAORework/issues/5)).
Phase 2.5 (release 0.3.0, the first public one) puts all of it in the window and adds adopting the mods you installed
by hand, `.7z` and `.rar` import, the load order and its conflicts, and mod safety checks (programs in a mod left out,
your antivirus scans every mod, downloads compared with the known official ones). Phase 2.6 (releases 0.3.1 to 0.6.0)
follows what real use shows: several mods at once, the six-tab window, combining hair and head mods, moving from
Vortex, and in 0.6.0 finding the mod behind a problem and keeping one copy of each. Phase 2.8 (release 0.7.0) installs
mods that run inside the game, such as DAO Lib, once you say you trust them, and 0.7.0 also brings what players
asked for on 0.6.0: *Remove from Library* and options inside a mod. Phase 2.10 (release 0.8.0) makes the window
calmer: one card on Home that says whether you can play, a page for each mod with the pictures it came with, what
each mod adds to character creation, and a guide to your first game with mods. Phase 2.11 (release 0.9.0) draws the
whole window with DAORework's own art, names every hairstyle, face and colour a mod adds, puts your saves back from a
backup, and takes a header picture of your own. 0.5.0 also carries the first parts of
three later pieces of work: mods that run inside the game, Steam on Linux (there is no Linux download yet) and the
file-format toolkit.

**Being built now: 0.10.0.** Which lines two mods change in the same game table, combining them where that's safe, and
a window you can use entirely from the keyboard or with a screen reader. What's on `main` already is in
[CHANGELOG.md](CHANGELOG.md), and the way to 1.0 is on the [roadmap page](https://daorework.dilly-world.net/roadmap).

## How it is built

DAORework is designed and directed by Amber Rastella, a C# developer, with an AI coding assistant (Anthropic's Claude)
writing much of the code. She sets the standards every change must pass and makes the calls that affect your files and
safety; the architecture rules in [docs/ENGINEERING_STANDARDS.md](docs/ENGINEERING_STANDARDS.md), the decisions in
[docs/adr](docs/adr), unit and screenshot tests, and a fault-injection suite that kills DAORework at every write all
gate each change, and every release is checked on a real install ([docs/testing](docs/testing)). Why it is built this
way, the research on AI and programming, and the water question are in
[docs/HOW_IT_IS_BUILT.md](docs/HOW_IT_IS_BUILT.md).

## Documentation

| Document | Purpose |
|---|---|
| [docs/SDD.md](docs/SDD.md) | Software Design Document: architecture, patterns, domain model |
| [docs/ENGINEERING_STANDARDS.md](docs/ENGINEERING_STANDARDS.md) | Mandatory coding rules, PR checklist, Definition of Done |
| [docs/ROADMAP.md](docs/ROADMAP.md) | Phase-gated project plan with task IDs and exit gates |
| [docs/CURRENT_STATE_AUDIT.md](docs/CURRENT_STATE_AUDIT.md) | Gap analysis of the code against the SDD, with the Phase 0 re-run |
| [docs/adr/](docs/adr/) | Architecture Decision Records |
| [docs/LEGAL_BOUNDARIES.md](docs/LEGAL_BOUNDARIES.md) | Legal and IP boundaries |
| [CONTRIBUTING.md](CONTRIBUTING.md) | Workflow: issues, branches, PRs, labels, the project board and verify-before-PR |
| [CHANGELOG.md](CHANGELOG.md) | Notable changes, Keep-a-Changelog format |
| [LICENSE](LICENSE) | PolyForm Noncommercial ([ADR-0020](docs/adr/0020-license-noncommercial.md)); ported code is listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) |

## The window

`DAORework.App` is the desktop application ([ADR-0010](docs/adr/0010-gui-avalonia-in-phase-1.md)):

```bash
dotnet run --project src/DAORework.App
```

Press *Find your game*: DAORework finds your install and documents folder, checks them, and **Home** says
in one card whether you can play and what to do next, with *Last change* and what is worth a look. **Mods** is one page for every mod, with a switch for each, search and sort, the ones found in your game, *Arrange* for
the load order and the files mods share, and *Move from Vortex* when it applies; **Fixes** has a switch for DXVK, and for the 4 GB patch where the copy allows it, and helps *When something goes wrong*;
**Saves** says how many saves aren't backed up, backs them up, and puts a backup's saves back; **History** lists every change to mods, fixes and saves in one list, each with *Undo*; and **Settings** holds your look,
this window, new downloads, the game folders and Troubleshooting, with the details to copy when asking for help.
Every change shows a preview before anything is written, and **Play**
starts the game. The window and the CLI below use the same use cases and app-data folders, so the two can be mixed
freely; the CLI keeps its own words (`activate`, `adopt`, `rollback`).

| | |
|---|---|
| ![The Library on the Mods tab](docs/screenshots/readme/02-library.png) | ![The plan shown before activating a mod](docs/screenshots/readme/03-activate-plan.png) |
| **Mods:** one line each, with its switch, and its own picture when it came with one | **Turn on:** a preview first, saying what could break quests, nothing written until Apply |
| ![Arranging the order of the mods that are on](docs/screenshots/readme/04-load-order.png) | ![The preview before managing mods found in the game](docs/screenshots/readme/05-adopt-plan.png) |
| **Arrange:** whose copy of a shared file wins; drag a mod, or send it to the top or bottom | **Manage:** mods you installed by hand, taken over without reinstalling |
| ![Where mods overlap, most serious first](docs/screenshots/readme/10-combined-files.png) | ![A round of Find the problem mod](docs/screenshots/readme/11-problem-search.png) |
| **Where mods overlap:** what your mods share, what could break quests first | **Find the problem mod:** half off each round, until one is left |
| ![The Fixes tab](docs/screenshots/readme/06-fixes.png) | ![History, one list for mods, fixes and saves](docs/screenshots/readme/07-rollback.png) |
| **Fixes:** DXVK, the 4 GB patch on copies that allow it, and when Steam's Verify integrity undid one | **History:** every change to mods, fixes and saves, each with *Undo* or *Undo to here* |
| ![Four looks on the Settings tab](docs/screenshots/readme/08-themes.png) | ![A look of your own with a background picture, in Settings](docs/screenshots/readme/09-custom-look.png) |
| **Looks:** four dark ones, each with its own scene, or *Korcari*'s plain lines | **Your own look:** your colour, and a picture of yours behind it |
| ![The guide on Home, at its Play step](docs/screenshots/readme/12-cozy-guide.png) | ![About this mod, with the pictures from its download](docs/screenshots/readme/13-about-this-mod.png) |
| **The guide**: your first game with mods, one step at a time, and *Skip the guide* hides it | **About this mod**: the pictures and words it came with, and a picture of your own if you like |
| ![Every hairstyle, face and colour a mod adds, by name](docs/screenshots/readme/14-what-it-adds.png) | ![The preview before putting a backup's saves back](docs/screenshots/readme/15-saves-put-back.png) |
| **What it adds:** every hairstyle, face and colour, by name and who it's for | **Put these saves back:** what comes back, what is replaced and what stays, before anything changes |

*Screenshots come from the automated window tests, with made-up mods.*

## What the command line does

- Detects Dragon Age: Origins installations: Steam libraries on any drive, GOG Galaxy and EA App registrations, the usual folders, or a folder you name with `detect --path`
- Finds the documents folder wherever it is, including a OneDrive-redirected Documents folder or another drive, and warns when saves sit somewhere else than the profile says
- Creates named runtime profiles (install directory, executables, documents folder, launch target)
- Diagnoses a profile and writes a JSON report with stable `DAO_*` codes
- Launches the game or the official launcher from a profile; a Steam install is started through Steam
  ([ADR-0022](docs/adr/0022-launching-steam-installs-through-steam.md))
- Summarizes the `override` and `AddIns` mod folders and writes a JSON inventory, optionally with SHA-256 hashes
- Recognizes known community fixes and mods from a [catalog](catalog/README.md) kept in the repository: DXVK with its version (and a 64-bit DLL the game cannot load), the 4 GB patch, and known-incompatible combinations
- Manages mods (`mods import`, `library`, `downloads`, `activate`, `deactivate`, `remove`, `adopt`, `vortex`, `status`, `rollback`, `recover`), fixes (`fixes apply`, `remove`, `status`, `rollback`, `recover`) and save backups (`saves backup`, `list`, `put-back`, `recover`), each change behind a plan, a backup and rollback
- Keeps the experimental runtime behind an explicit placeholder that fails on purpose

The CLI is the scripting surface; the window above does the same things with buttons and pickers.

## Requirements

- .NET SDK 10 (the exact version is pinned in `global.json`)
- Windows for detection and launching. The code builds and its tests run on Linux and macOS too.
- PowerShell 7 for the two gate scripts in `scripts/`

## Build and test

```bash
dotnet build DAORework.sln
dotnet test DAORework.sln
```

## Commands

Run the CLI from the repository root with `dotnet run --project src/DAORework.Cli -- <command>`.
`--help` works on every command and group.

```text
$ dotnet run --project src/DAORework.Cli -- --help
COMMANDS:
    detect            Detect Dragon Age: Origins installations and documents folders
    init              Create a runtime profile, pre-filled from the best detected install
    profiles          List saved runtime profiles
    profile           Show or edit a runtime profile
    diagnose          Validate a saved runtime profile and write a diagnostic report
    launch            Launch Dragon Age: Origins using a saved profile
    support-bundle    Write one zip with the profile, diagnostics, mod inventory and logs, for a bug report
    mods              Inspect the mod folders, import mods into the library, and activate them
    fixes             Apply managed fixes to the game install folder, with a backup: the 4 GB patch and DXVK
    saves             Back up saved games, and put them back
```

A typical first session, with the profile name defaulting to `Default` where it is omitted:

```bash
dotnet run --project src/DAORework.Cli -- detect
dotnet run --project src/DAORework.Cli -- init Default
dotnet run --project src/DAORework.Cli -- profile set-path Default install "D:\SteamLibrary\steamapps\common\Dragon Age Ultimate Edition"
dotnet run --project src/DAORework.Cli -- profile show Default
dotnet run --project src/DAORework.Cli -- diagnose Default
dotnet run --project src/DAORework.Cli -- launch Default
dotnet run --project src/DAORework.Cli -- mods inspect Default
dotnet run --project src/DAORework.Cli -- mods inventory Default --hash
```

`mods import <path>` adds a downloaded mod (`.dazip`, `.zip`, `.7z`, `.rar` or extracted folder) to DAORework's own library
without installing it, after your antivirus has scanned it (a mod it reports is refused), and `mods library` lists
the library. Programs inside a mod are named and left out, except in a mod that runs inside the game, which
`mods activate <id> --allow-programs <id>` puts in your game folder (`--yes` doesn't cover it). A download of a mod the catalog knows is compared
with the official downloads it records, and a copy that differs from all of them is pointed back to the mod's page.
From there, with `-p <profile>` choosing the
documents folder:

```bash
dotnet run --project src/DAORework.Cli -- mods activate <mod id> [<mod id> ...] --dry-run --files  # show the plan only
dotnet run --project src/DAORework.Cli -- mods activate <mod id>      # shows the plan, then asks
dotnet run --project src/DAORework.Cli -- mods activate <mod id> --option "rules_core=Vanilla"   # a mod that comes with options
dotnet run --project src/DAORework.Cli -- mods deactivate <mod id>
dotnet run --project src/DAORework.Cli -- mods remove <mod id>        # out of the library, to the Recycle Bin
dotnet run --project src/DAORework.Cli -- mods status                  # what is active, and the backups to roll back to
dotnet run --project src/DAORework.Cli -- mods rollback                # undo the last change from its backup
dotnet run --project src/DAORework.Cli -- mods recover --finish        # or --rollback, after a change was cut short
dotnet run --project src/DAORework.Cli -- mods adopt --dry-run         # mods installed by hand that DAORework could take over
dotnet run --project src/DAORework.Cli -- mods adopt "override:Better Hair" addin:Extra_Dog_Slot   # shows the plan, then asks
dotnet run --project src/DAORework.Cli -- mods vortex                   # the mods Vortex still manages, and the next step
dotnet run --project src/DAORework.Cli -- mods vortex copy              # add a copy of each to your library; nothing in the game changes
dotnet run --project src/DAORework.Cli -- mods downloads                # mods in your Downloads folder, or a folder you name with --folder
```

Every change backs up what it will replace first, and a file DAORework did not put there is never
overwritten: the plan is blocked instead. `--yes` applies without asking; without it, a script is refused.

`fixes` applies well-known fixes to the game's install folder the same way: plan first, then a backup,
then the change, and `fixes remove` or `fixes rollback` puts the original files back. There are two: the
4 GB patch, which lets the 32-bit game use 4 GB of memory, and DXVK, which runs the game's Direct3D 9 on
Vulkan, from a release you download from [its GitHub releases](https://github.com/doitsujin/dxvk/releases). The 4 GB
patch is refused for Steam's protected `daorigins.exe`, which Steam will not start once changed
([ADR-0023](docs/adr/0023-steam-protected-executable.md)):

```bash
dotnet run --project src/DAORework.Cli -- fixes apply laa --dry-run   # show the plan only
dotnet run --project src/DAORework.Cli -- fixes apply laa             # patch bin_ship\daorigins.exe, after a backup
dotnet run --project src/DAORework.Cli -- fixes status                # what is applied, and whether Steam has undone it
dotnet run --project src/DAORework.Cli -- fixes remove laa            # put the original exe back
dotnet run --project src/DAORework.Cli -- fixes apply dxvk "C:\Users\you\Downloads\dxvk-2.3.tar.gz"   # its x32\d3d9.dll
dotnet run --project src/DAORework.Cli -- fixes remove dxvk
```

DXVK replaces a `d3d9.dll` already in `bin_ship` only when it is DXVK too (an upgrade or downgrade, with
the old one kept so `fixes remove dxvk` puts it back); ReShade or any other wrapper blocks the plan.

Close the game first. DAORework never asks for administrator rights, so an install under
`Program Files` needs DAORework itself run as administrator (a Steam library elsewhere does not).

`saves backup Default` copies your saves into DAORework's own folder (keeping the newest 10 by
default, `--keep N` to change it) and `saves list Default` shows them. A backup never changes your saves folder.
`saves put-back <backup-file> -p Default` puts a backup's saves back (close the game first): it shows what
changes, asks, and backs up today's saves before it starts. `--dry-run` only shows it. If it stops part way,
`saves recover --finish` or `saves recover --rollback` settles it. If DAORework can't tell how far it got,
`saves recover --keep` keeps your saves as they are, and any backup can be put back again.

For a bug report, `dotnet run --project src/DAORework.Cli -- support-bundle Default` writes one zip
with the profile, diagnostics, mod inventory and recent logs, with your user name replaced by `<user>`.
Folder names you chose yourself stay in, so look through it before you share it.

`profile` has `list`, `show`, `set-target <profile> <Game|OfficialLauncher>` and
`set-path <profile> <install|game|launcher|documents> <path>`. `profiles` is a shortcut for
`profile list`.

Exit codes: `0` success, `1` an expected failure (for example a profile that does not exist),
`2` invalid usage, `70` an unexpected error, which is also written to the log.

## Local app data

Everything DAORework keeps is under `%LOCALAPPDATA%\DAORework` (on Linux and macOS, the local application data
folder that .NET reports):

```text
profiles/            one {name}.json per runtime profile
mod-profiles/        named sets of mods, one {name}.json each
library/             each mod you added, unchanged, with its {id}.mod.json
deployments/         what is on in each documents folder, the options picked there, and a change cut short
deployment-backups/  what each change replaced, for Undo
save-backups/        your save backups
locks/               empty files, so two copies of DAORework never change the same saves at once
problem-searches/    a search for the problem mod still under way
play-history/        your recent games, for Since your game last worked
vortex-handovers/    a move from Vortex still under way
looks/               custom looks
reports/             dao-runtime-report-*.json and dao-mod-inventory-*.json
logs/                one file per day
file-checks.json     which files were read already, so a start is quick; safe to delete
preferences.json, new-downloads.json
```

Every JSON document carries a `schemaVersion`. Older documents are migrated when they are
loaded, and every write is atomic, so an interrupted save never leaves a half-written file.

## Solution structure

```text
DAORework/
├── src/
│   ├── DAORework.Core/              # Domain: value objects, models, diagnostic codes (no I/O)
│   ├── DAORework.Application/       # Use cases, ports and diagnostic rules
│   ├── DAORework.Infrastructure/    # Adapters: file system, process launching, JSON persistence
│   ├── DAORework.Cli/               # Spectre.Console.Cli commands and renderers
│   └── DAORework.App/               # Avalonia window: one view + view model per page
├── tests/
│   ├── DAORework.Core.Tests/            # Value objects and domain rules (pure)
│   ├── DAORework.Application.Tests/     # Use cases and rules on a mock file system
│   ├── DAORework.Infrastructure.Tests/  # Adapters against a temp directory, migrations
│   ├── DAORework.Architecture.Tests/    # Dependency and forbidden-API rules (NetArchTest)
│   ├── DAORework.Cli.Tests/             # Commands end to end, exit codes
│   └── DAORework.App.Tests/             # Pages rendered headlessly, screenshots, view-model flows
├── docs/                            # SDD, standards, roadmap, audit, ADRs
├── scripts/                         # CI gates and the owner's real-install check
├── .github/                         # CI workflow, PR and issue templates
├── Directory.Build.props            # Shared build settings: warnings as errors, analyzers
├── Directory.Packages.props         # Central package versions
└── DAORework.sln
```

The layering and the rules behind it are in [docs/SDD.md](docs/SDD.md) §4 and are enforced
by the architecture tests.

## Contributing

Read [CONTRIBUTING.md](CONTRIBUTING.md) first. One task, one branch, one PR; a task is shown
working before its PR is opened. The next tasks are in [docs/ROADMAP.md](docs/ROADMAP.md).

## License

Free, with its source public, under the [PolyForm Noncommercial License 1.0.0](LICENSE)
([ADR-0020](docs/adr/0020-license-noncommercial.md)): you may use, change and share DAORework, and build on it, for
any noncommercial purpose, as long as you pass on the license and its copyright notice. Nobody may sell it. Dragon
Age: Origins is the property of BioWare and Electronic Arts; this project ships none of it.
