# ADR-0069: Naming what a mod adds to character creation

- **Status:** Accepted (by the owner, 2026-12-19, with §1 and §2 amended that day: tidied names, a setting to
  show them as written, and a line saying why an uncounted mod names nothing; and §2
  on 2026-12-28: a lone 0 at the end goes)
- **Date:** 2026-12-18

## Context
*What you got* (P2.10-03, [ADR-0050](0050-a-calmer-window.md) §4) counts what each mod's `chargenmorphcfg.xml` adds
to the character creator: *Adds 12 hairstyles*. The owner brought *See what it adds* forward into 1.0 on 2026-12-09
(P2.11-16): on *About this mod*, every hairstyle, face and colour a mod adds, by name and who it's for, beside the
download's own pictures ([ADR-0049](0049-pictures-and-words-a-mod-brings.md)), and the same list wherever a mod's
options are chosen ([ADR-0053](0053-options-inside-a-mod.md)).

The file is already read for counting ([ADR-0025](0025-combining-chargenmorphcfg.md), amended): a `<morph_config>`
root, sections (`hairs`, `heads`, the colour lists, ...), groups by race and body (`human_male`, `elf_female`, ...) in
most sections, and `<resource>` entries with a `name`. No other format is needed. What the SDD doesn't cover is what a
*name* is, and how to say who an entry is for, since the file has no words meant for a player.

## Decision
1. **The same reading, nothing new read.** The entries counted are the entries named: those a mod's copy offers that
   the game's own copy doesn't, else that every mod's copy doesn't share (ADR-0050 §4). Where a mod can't be counted
   it can't be named either: *About this mod* says *Adds to character creation*, as the row does, and under it why,
   in plain words: *DAORework can't name what it adds: it couldn't read your game's own list to see what's new.*
   *(Amended 2026-12-19 by the owner, who asked for that line.)*
2. **A name comes from the entry's `name`, tidied by a fixed rule unless the player asks for it as written.** The
   `name` is the only name the file holds, and the game shows none. *(Amended 2026-12-19 by the owner: "Tidy them",
   with a setting for players who want the files' own names. The first version showed them only as written.)*
   - **Tidied, the default:** a model or texture ending (`.mmh`, `.msh`, `.mop`, `.mao`, `.dds`, `.tga`) is dropped;
     then, at the start only, the codes on this list: the race and body codes `hm`, `hf`, `em`, `ef`, `dm`, `df`,
     `qm`, `qf` and the part codes `har`, `hed`, `brd`, `tat`, `skn`, and `eye` only after a race and body code,
     since it's also a word (`hf_eye_blue` reads *Blue*, `eye_of_storm` *Eye of storm*); `_` becomes a space and the
     first letter a capital. `hf_har_braid_long` reads *Braid long*. Words are never changed, added or reordered, and
     the first word not on the list ends the dropping, so `t3_har_copper` reads *T3 har copper*. One `0`
     standing alone at the end goes too *(amended 2026-12-28 by the owner)*: `mhair1_0` reads *Mhair1*, while `ha10`,
     `long_10` and a name that is only `0` keep theirs. A name with nothing
     left is shown as written, and two names in one list that tidy alike are both shown as written, so neither hides
     the other. Invisible format and control characters are dropped before tidying, and the 80-character cut (§4)
     comes after it.
   - **As written:** Settings has *Show them as the mod's files write them*, remembered for the player. Until
     Settings' new layout lands (#412) it is a card after *Motion*; it then moves into *This window*.
   - Entries without a `name`, or with one of nothing but invisible characters, are one line that says how many,
     either way: *Unnamed*, or *Unnamed (5)*. The same name twice under one kind (another `cut`, another race) is
     listed once.
   - ADR-0050 §4's *never guessed* is about counts: what is counted, and against what. Tidying changes no count and
     lists nothing that wasn't counted; it applies a fixed rule to words the file already has. So ADR-0050 needs no
     amendment.
3. **Who it's for comes from the groups above the entry,** read together as one list of words, so `human` above
   `female` is a human female. In a group's name, split at `_`, the words `human`, `elf`,
   `dwarf` and `qunari` are the race, and `male` and `female` the body: *Human and elf, female*. Each race keeps its
   own bodies, so races for different bodies are said apart, *Human, female · Dwarf, male*, and nothing is claimed
   that the file doesn't list. A colour also says which list it's in, from the section's name without `_colors`:
   *Hair*. A group with neither is named as written. An entry with nothing above it is for *Anyone*.
4. **Shown by kind, folded.** Under the line of what it adds, each kind is one fold, its header the count the row
   uses (*12 hairstyles*), and inside it each *who it's for* with its names. Every fold starts closed, so a mod with
   800 hairstyles takes a line until it's opened. `Other` entries (the colour lists that repeat the hair colours, and
   sections DAORework has no word for) are counted as before and not listed. A mod's file is made by anyone, so what
   it says is kept safe to lay out: a name or group shows at most 80 characters with no invisible format or control
   characters, and a cut never splits a character such as an emoji. A group shows its first 200 names and then *and
   40 more*, and a kind its first 50 groups and then *And 40 more names* (the fold's header keeps the full count). A
   copy nested deeper than 8 is treated as unreadable (the game's own is 3 deep).
5. **The same list in the *Turn on* preview,** under the choices of a mod with options. `chargenmorphcfg.xml` is never
   part of an option (ADR-0053 §1), so the list is the same whatever is picked.
6. **Nothing leaves the player's PC.** The names are read from the player's own files each time and kept in memory
   only; none is written, shipped or sent.

## Consequences
- A player sees which hairstyles a mod brings before turning it on, using a list DAORework already reads.
- Tidied names read better where a mod follows the game's own scheme. One that doesn't keeps its own words, and a
  code not on the list stays; the list grows only by amending this ADR.
- `preferences.json` gains `namesAsWritten`. Missing from an older file it reads as tidied, so the schema stays 1.
- A mod whose groups use other words shows them as written, which can look like an id.
- *Try it on* (P2.12-17) can show these same entries drawn, once models can be read (P2.12-15).

## Alternatives considered
- **Friendly names made from the parts** (`hf_har_long01` → *Long 1, human female*): reads codes as words and
  numbers as order, which is a guess. Tidying only drops what's on a fixed list.
- **Names only as written** (the first version): the owner found them hard to read, and asked for a choice.
- **Every entry the mod's copy lists:** most copies hold the whole base list, so this would name the game's own.
- **Names behind *Details* only:** the owner asked for them on the sheet, beside the pictures.
- **One long list, unfolded:** a mod with hundreds of entries would push everything else off the sheet.
