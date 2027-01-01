# How DAORework talks

The words in the window ([ADR-0026](adr/0026-workflow-first-layout.md)). Every view, status line, error and plan
summary follows these rules. The command line keeps its own words; see the end.

## The six rules
1. **Talk about the player's game, not the code.** Say what happens to their game: *Turn on Long Hair*, not
   *Activate long-hair-f7b55346*. Name mods by their names, never their ids.
2. **Details only when asked.** Ids, file lists, sizes, folder paths and diagnostic codes go behind *Details*, in a
   tooltip, or in *Copy details for a bug report*. The first line is what a player needs to decide.
3. **Say each reassurance once.** The footer says *Every change to your game can be undone*. A preview does not repeat that a
   backup is taken, and a panel does not open with a paragraph of explanation.
4. **Let messages go.** A success message fades after a few seconds and says what happened (*Turned on Blue Hair.*).
   An error stays until it is dealt with, and its first button fixes it or shows how.
5. **Write as a person does.** *1 file*, *2 files*, never *file(s)*. *2 minutes ago*, *Today, 18:05*,
   *Yesterday, 21:40*: local time, never UTC. Sizes rounded (*2.1 MB*), and only where they matter.
6. **One main button per screen.** It names the action (*Apply*, *Back up now*, *Set up DXVK*), never *OK* or
   *Submit*. Everything else is a plain button or a link.

## Words

| Say | Not | Notes |
|---|---|---|
| Turn on / Turn off | Activate / Deactivate, Apply / Remove | For a mod or a fix. The switch says *On* or *Off* beside it. |
| Manage | Adopt | Taking over a mod the player installed by hand. |
| Take them over | Manage all, adopt all | The next step's button for everything found in the game. |
| Manage it, Add anyway | Duplicate detected | Asked before adding a mod that looks already held ([ADR-0039](adr/0039-look-first-and-keep-one-copy.md)). Always *looks like*: names can't prove it. |
| Keep this one, Remove the other copy | Delete duplicates, dominant copy | On a mod with copies ([ADR-0039](adr/0039-look-first-and-keep-one-copy.md)). |
| Remove from Library | Delete, uninstall | Takes any mod out of the Library, to the Recycle Bin ([ADR-0039](adr/0039-look-first-and-keep-one-copy.md)). A mod that is on is turned off in the same preview. |
| Keep one of each, Keep all of them | Remove all duplicates, dedupe | Every set of copies in one preview ([ADR-0039](adr/0039-look-first-and-keep-one-copy.md)). *Keep all of them* leaves a set as it is. The next step says *in your Library more than once*: a part of a mod counts, so *twice* wouldn't always be true. |
| Left out, needs a look | Failed, skipped, error | What a batch went on without (P2.6-53): *Left out: Blue Hair.* in the preview, *Blue Hair needs a look: ...* once it is done. |
| Could break quests, Only looks | High risk, cosmetic | How a shared file is ranked by its kind (P2.6-54). Always *could*: a kind of file can't prove it. |
| Also in, Keep ZDF Complete | Subset, contained mod | A mod inside a bigger one ([ADR-0041](adr/0041-mods-inside-mods.md)). *Looks to be in* when an archive was compared by name. |
| Find the problem mod, Round, Still happening, It's gone, Put everything back | Bisect, binary search, a bare Yes / No | Finding which mod causes a problem ([ADR-0042](adr/0042-finding-the-problem-mod.md)). Each answer says what it means: *Yes, still happening. The problem is in the 44 still on*. |
| Since your game last worked, If your game last worked | Last known good, snapshot | The last game with other mods ([ADR-0043](adr/0043-last-known-good.md)), on Fixes under *When something goes wrong* ([ADR-0066](adr/0066-the-window-made.md) §3). The card's title is the player's own question; what it says is always *if*, as DAORework can't see whether that game worked. |
| Options, Pick one, As it comes | Variants, installer, FOMOD | A mod that ships several versions of a file ([ADR-0053](adr/0053-options-inside-a-mod.md)). Each choice is named by its folder, and each option by its folder below that, as the author named them. *As it comes* is the option in the folder they share. |
| Who wins, Swap | Conflict resolution | Mods with different files of the same name, in a *Manage* preview. |
| Found in your game | Installed by hand, unmanaged | A tag on the mod, and a filter. |
| Undo, Undo to here | Roll back, Roll back to before this | *Undo* is always confirmed first. |
| History | Changes, backups | The list of changes. A save backup stays a *backup*. |
| Put these saves back, Put them back, The saves you had before | Restore, overwrite, revert | A backup's saves, back in the game ([ADR-0068](adr/0068-putting-saves-back.md)). It *goes back to this backup's* for the quick save and autosave, as the game writes those again and again. An undone one leaves History, and the undo's own line there says *Put back the saves you had before*. An undo with no save to change offers *Remove from History*. *Put everything back* stays *Find the problem mod*'s. |
| Putting saves back didn't finish; Finish putting them back | Interrupted restore, recovery | One that stopped part way ([ADR-0068](adr/0068-putting-saves-back.md) §3). Both ways out are asked first. |
| Keep my saves as they are | Discard, clear, reset the journal | The one way on when a put-back that stopped can be neither finished nor taken back ([ADR-0068](adr/0068-putting-saves-back.md), amended). It changes no save, and asks first. |
| Preview | Plan | What a change will do, shown before *Apply*. |
| Arrange | Load order, priority | *When two mods change the same file, the lower one wins.* |
| Add mods | Import | Adding never changes the game. |
| Play | Launch game | The one large button. |
| New profile… | Add, create, manage profiles | The profile menu's last entry ([ADR-0066](adr/0066-the-window-made.md) §1). Its sheet's button is *Create*. With none, *Welcome*'s *Find your game* makes the first, named *Default* ([ADR-0072](adr/0072-the-first-run-made.md) §1), and the header shows no *New profile…* beside it. |
| Welcome, One thing first, Not ready yet, Ready to play | Not checked yet, Almost there, Setup incomplete | Home's one headline ([ADR-0050](adr/0050-a-calmer-window.md) §1), always with one sentence and one button. |
| A change stopped; Finish it, Put it back | Interrupted apply, recovery, roll back | A change cut short part way ([ADR-0066](adr/0066-the-window-made.md) §2). Both ways out are asked first. |
| Making your changes, Done, Starting your game | Applying, deploying, success, launching | What Home says for a moment ([ADR-0066](adr/0066-the-window-made.md) §2). |
| Last change; Undone: Turned on Blue Hair | Latest backup, rolled back | Beside Home's headline, with *Undo* until it's undone. |
| About this mod, Previous, Next, Close | Mod details, properties, mod page | A mod's own sheet, beside the list ([ADR-0066](adr/0066-the-window-made.md) §3). *Open the mod's page* stays the link to its web page. |
| Adds 12 hairstyles, Adds to character creation, Character creation has 48 more hairstyles | Entries, morphs, resources | What a mod gave the player ([ADR-0050](adr/0050-a-calmer-window.md) §4). Only counted, never guessed: with no count, *Adds to character creation*. |
| Add a picture | Upload, set thumbnail | The player's own picture for a mod ([ADR-0049](adr/0049-pictures-and-words-a-mod-brings.md)). |
| Motion: Follow Windows, On, Off | Animations, effects, reduced motion | Whether the pictures move ([ADR-0057](adr/0057-motion.md)). |
| Behind the header: The look's own, Your own, Nothing | Banner, custom header, disabled | What the header shows ([ADR-0065](adr/0065-your-own-header.md)). *Try it* and *Save it* are for the one DAORework comes with. |
| List, Cards | Grid view, tiles | How *Your mods* is shown. |
| Skip the guide, Show the guide again, You're set | Tutorial, onboarding, wizard | The cozy guide ([ADR-0051](adr/0051-the-cozy-guide.md)). Never *simply* or *just*. |
| Add-in | addin, DAZIP mod | A packaged `.dazip` mod; the game lists it under Downloadable Content. |
| Priority 100 · wins, Add-ins sharing files | Add-in load order, conflict | An add-in's tag and filter on Mods (P2.5-23). *Priority* is the game's own field in `AddIns.xml`, so it keeps that name; the override load order stays *Arrange*. *Wins* or *loses* only when another add-in has a file of the same name. From 0.8.0 it is under *Details* on *About this mod* ([ADR-0050](adr/0050-a-calmer-window.md) §2). |
| Override mod | override folder mod | Files that replace the game's own. |
| Runs in the game, I trust this mod and where I got it | Native mod, DLL mod, plugin, ASI | A mod whose program goes into the game folder ([ADR-0033](adr/0033-mods-that-run-inside-the-game.md)): its kind on *About this mod*, and the tick box its preview asks every time. |
| A plugin for DAO Lib | DAO Lib plugin mod, extension | The one place *plugin* is said: a mod DAO Lib loads, in the preview when DAO Lib isn't in the game ([ADR-0033](adr/0033-mods-that-run-inside-the-game.md) §5a). Its kind is still *Runs in the game*. |
| changed outside DAORework | Not in effect, tampered, corrupted | On the row of a mod that runs in the game and is on, when a program file it placed is gone or was changed ([ADR-0033](adr/0033-mods-that-run-inside-the-game.md) §4). Its details name the file and say *Turn it off and on again to put it back*. An edited `.ini` never says it. |
| Where mods overlap; Combined, so both work | Combined files, conflicts, merged files | Files more than one mod ships, *Could break quests* first ([ADR-0050](adr/0050-a-calmer-window.md) §5). *Combined, so both work* is the files DAORework merges, such as `chargenmorphcfg.xml`. |
| New downloads | download watcher, auto-import | Mods noticed in the player's Downloads folder ([ADR-0034](adr/0034-picking-up-new-downloads.md)). *Add*, *Not this one*, *Add all*. |
| Move from Vortex | Vortex handover, migrate | The card that takes mods over from Vortex ([ADR-0028](adr/0028-taking-over-from-vortex.md)): *Copy*, *Purge in Vortex*, *Turn them on*. |
| Placed by Vortex | Vortex-deployed | A tag on a mod Vortex installed ([ADR-0028](adr/0028-taking-over-from-vortex.md)), named as Vortex names it. |
| Your game folder, your documents folder | install directory, `UserDocumentsDirectory` | The folder names appear only in *Game folders*. |
| Check the game, Check again | Run diagnostics | Diagnostics are *Troubleshooting* in Settings. |
| Copy details for a bug report, Save a support bundle | Export support bundle | Copying comes with the Settings move (P2.5-27). |

A wait says what it's doing in the footer, in the *-ing* form: *Reading your mods*, *Working out the preview*.

## Patterns

**A preview**: a title that is the action, one line of what it changes, any warning, then the buttons.
> **Turn on Blue Hair**
> Copies 3 files into your game.
> ⚠ Red Hair and Blue Hair both change hair.dds. Red Hair's is used, since it's lower in the order.
> [Apply] [Cancel] Details

A preview reads in one screen however big the change is. What stops it comes first, each cause once, with what to do.
Warnings are grouped by the mods involved, and every file is behind *Show details*.
> **Turn on 63 mods**
> Can't go ahead yet: 1 problem to sort out first.
> ⚠ **Luma runs inside the game, so it's turned on by itself, after you say you trust it.**
> It stays in your Library, off. Use its own switch.
> ⚠ 376 files are in more than one mod. For each one, the mod lower in the order wins.
> ⚠ JB3 wins over Commoner Clothes: 120 textures and models.
> [Leave out Luma] [Cancel] Show details

**A success**: what happened, in the past tense, with the thing's name. Optionally *Undo*.
> Turned on Blue Hair. · Undo

**An error**: what went wrong for the player, then what to do; the code goes in the details.
> Couldn't check the 4 GB patch: the game file couldn't be read. Make sure the game isn't running, then *Check again*.
> Details: `DAO_LAA_UNREADABLE`

**An empty list**: what will appear here, and how to get it.
> No changes yet. When you turn a mod or fix on or off, or put saves back, it shows here.

**A confirmation**: the question names the thing; the buttons name the choices.
> Undo back to before "Turned on Long Hair and Short Hair"? · [Undo] [Keep it]

## Tone
- Friendly and brief. A short sentence beats a long one.
- No blame (*couldn't*, not *you failed to*), no exclamation marks, no jokes in errors.
- A little flavour is welcome where nothing is at stake (*Nothing needs you. Enjoy the game.*), never in a
  warning or a preview.
- Red is for danger only (ADR-0016): a warning is amber, a success green, the rest the theme's own colours.

## The command line
The CLI keeps `mods activate`, `mods adopt`, `mods rollback` and its other verbs, since scripts and guides use them.
Its help text names the window's word where they differ (*`mods adopt`: manage mods found in your game*). Its output
may stay more detailed, since people who use it ask for detail.
