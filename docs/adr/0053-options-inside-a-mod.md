# ADR-0053: Options inside a mod

- **Status:** Accepted (by the owner, 2026-12-02, merging #273)
- **Date:** 2026-12-01

## Context
Players on 0.6.0 asked to pick between the versions a mod ships, as the old Dragon Age mod manager let them
([#266](https://github.com/arastella625/DAORework/issues/266)). [ADR-0040](0040-combining-more-than-one-file.md) put
this second in its order, after its count found `rules_core.ncs` in seven versions inside one mod.

Read on the owner's library on 2026-12-01, by file name only:

| Mod | How the versions are laid out |
| --- | --- |
| *DA2 Style 2-Handed Weapons* | `rules_core/` in 10 versions, some two folders deep, and `talent_singletarget/` in 2 |
| *Ashes inspired* | three folders, each a whole robe |
| *Character Creator* | `textures/high` and `textures/medium` |
| *Hairstyle Day* | `EF/A` and `HF/A` |
| *Headdress and more* | a base file, and `Optional colors/<colour>/` folders with the same name |

None of them says which is which in a file DAORework can read. Each puts the versions in folders side by side, and gives
every version the same file name. The game finds an override file by name in any folder, so only one can be used.
Today the copy listed last wins, silently (ADR-0012), and the player never chose it.

## Decision
1. **A file name in more than one folder of one mod is a choice.** It counts only when the copies differ: same name, same
   content is not a choice. Only files the game reads as data count, so readmes and pictures are left out, and so is
   `chargenmorphcfg.xml`, whose copies are all combined (ADR-0025). Add-ins are left out, since their files live in
   their own folder, and so are mods that run inside the game.
2. **The folders are the options.** Folders that hold copies of the same names form one choice, so one mod can have
   several choices, as *DA2 Style 2-Handed Weapons* has two. A choice is named by the folder its options share, and each
   option by its folder below that, as the mod's author named them. An option in that shared folder itself is
   *As it comes*.
3. **Only the copies are picked.** A pick decides which copy of each of the choice's names goes into the game. Every
   other file goes in as today, so a folder that holds both an option and the mod's other files keeps them. A name the
   picked option doesn't hold keeps today's rule.
4. **The pick belongs to the profile.** It is kept with what is on in that documents folder, so two profiles can pick
   differently, and *Undo* puts back an earlier pick with the rest of that change. A pick stays when its mod is turned
   off, so turning it on again asks nothing. The owner chose this.
5. **Turning on asks.** The *Turn on* preview lists each choice with its options, and *Apply* waits until every choice
   has a pick. Nothing is picked for the player. The owner chose this too. Missing picks offer no *Turn on without*: the
   player picks instead. Only the player's own *Turn on* asks. A new order, *Put everything back* or *Keep this one*
   use a recorded pick, or else give the game the last copy as before, so none of them stops to ask.
6. **A mod already on keeps what it has.** Its pick is read from the copies it deployed, so nothing in the game changes
   until the player changes it. Copies that match no one option mean no pick, and it keeps giving the game the last copy.
   The option is read only while the mod stays on, so one placed before picks existed asks once if it is turned off
   and on again.
7. **The pick can be changed later,** from the mod's page, with a preview like any change.
8. **The row says so first.** The mod's page says how many options it has, naming each choice when there are several,
   and, once picking exists, that turning it on asks. Until then it says the game gets the last copy.

The work goes in that order: recognising options and saying so (P2.6-83), picking when turning on (P2.6-84), changing a
pick (P2.6-85), and `mods activate --option` on the command line (P2.6-86). On the command line a choice and an option are
named as the window names them, and naming a mod that is already on with another option changes its pick.

## Consequences
- A mod with options does what its author meant, and a player sees which version they have.
- A mod with no options works exactly as before, since nothing in it is a choice.
- The deployment record gains the picks. A record without them reads as no picks.
- A mod whose options differ in name, not only in folder, isn't seen as having options. None of the five above does that.
- An option that ships an extra file of its own still puts that file in the game when another option is picked, as today.
  It has a name no other option has, so nothing is replaced by it.
- Names alone decide what a choice is, so two folders that happen to ship a file of the same name read as a choice. The
  player can pick either and gets what they get today with one of them.

## Alternatives considered
- **Read an installer file, such as FOMOD's.** None of the five ships one. It can come later for mods that do.
- **One pick for every profile.** Simpler to explain, but changing it would change every profile at once, and *Undo* could
  not bring an old pick back.
- **Pick the first option and let the player change it.** One step fewer, but it guesses, and a guess can break a game the
  player thinks they set up.
- **A whole folder as the option.** Simpler to show, but *Headdress and more*'s base folder also holds its hair mesh,
  which would be left out with the folder.
