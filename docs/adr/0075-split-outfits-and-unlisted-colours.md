# ADR-0075: Saying when an outfit is split between mods, and when a mod's colours aren't listed

- **Status:** Accepted (by the owner, 2026-12-31, with all five recommendations)
- **Date:** 2026-12-31

## Context
On 2026-12-31 the owner saw odd clothes in the game and only one set of eye colours in character creation. Their own
files showed two causes. DAORework had placed every file as it promises to, and said nothing about either.

**Split outfits.** An outfit is a mesh, its shape (`hf_cth_com_0.msh`), and a set of textures sharing a stem:
`pf_cth_coma_0d.dds` is the colour, `_0n` the normal map, `_0s` the shine and `_0t` the tint. Several outfit mods each
shipped a mesh and its whole set. *JB3*, a large retexture pack lower in Arrange, also had the `_0d` files, so its
colours won while the outfit mods' meshes and other textures stayed. Colours painted for one shape don't line up on
another. Moving *JB3* to the top of Arrange fixed it. DAORework listed each file's winner, tagged *Only looks*, but not
that the winners of one outfit don't belong together.

**Unlisted colours.** An eye mod shipped 30 tint files (`vi_eye1.tnt`), and no active mod's `chargenmorphcfg.xml`
named them. The character creator offers only what that file lists, so none of them showed.

What is known about the formats, and how:

- The toolset wiki's [Mao](https://datoolset.net/wiki/Mao) page describes a `.mao` as what ties a model to its
  textures, and its [armour tutorial](https://datoolset.net/wiki/Adding_custom_armor_tutorial) names them
  `hf_rob_xmpl_0d` and `em_arm_exmp_0n`, with the material named the same without the texture type. *Both were read
  only as search summaries on 2026-12-31, as the wiki refused direct requests. P3-19 reads them before any code.*
- That a mesh's name and its textures' names can differ in the body code (`hf` and `pf`) and a variation letter (`com`
  and `coma`) comes from the owner's files, one outfit's worth.
- The sections of `chargenmorphcfg.xml` are known from the owner's game (ADR-0025, amended; `ChargenMorphEntries`).

[ADR-0025](0025-combining-chargenmorphcfg.md) rejected generating that file from the names of files on disk, because it
guesses from names and needs the base game's list. Anything that lists colours has to answer both.

## Decision

### 1. An outfit is split when its shape and part of its textures come from one mod, and the rest from another
A pure rule in Core, `SplitOutfits`, reads the `ConflictReport` a plan already has, and the names inside the mods'
archives, which `ReadLoadOrderDetails` reads for Arrange today. No mesh or texture is opened. It reports an outfit when
all of these hold:

1. One mod's mesh (`.msh`) is the one the game gets. Call it the outfit's mod.
2. That mod also ships the colour texture (`_0d`) of a set that goes with the mesh, and **another mod's copy wins**, with
   different content.
3. At least one of the outfit mod's `_0n`, `_0s` or `_0t` in the same set is the one the game gets.

Whoever wins is taken after a mod's options are picked ([ADR-0053](0053-options-inside-a-mod.md)). An outfit is left
out when a file in it also exists in the override folder outside DAORework, or inside an active mod's archive, because
which copy the game uses there isn't known. The plan doesn't hold the archives' names, so the use case of §5 reads them
for the preview and `mods plan` too; otherwise those would report an outfit that Arrange leaves out.

### 2. A mesh is matched to its textures by name, inside one mod
- Names are compared without letter case. From a texture, drop `_0d`, `_0n`, `_0s` or `_0t`; from a mesh, drop the last
  `_` and number. Then split off the body code at the start.
- They go together when the second letter of the body code (`f` or `m`) is the same, and the rest is equal or the
  texture's has one more letter at the end: `hf_cth_com_0` and `pf_cth_coma`.
- Only the parts `cth`, `arm` and `rob` (clothes, armour and robes) count at first. The list grows by amending this ADR,
  from counts on real libraries.
- A name that doesn't fit is never reported. **Missing an outfit is better than a false alarm.**

The same mod shipping the mesh *and* its own copy of the colours is the stronger evidence. The name only says which of
its textures go with which of its meshes.

### 3. A recolour made for the outfit stays quiet where that can be told
A recolour made for that very mesh often ships only the `_0d`, so its files look exactly like the problem. Names and
winners can't tell the two apart for certain, so:

- **When every texture the winning mod ships is also in the outfit's mod, nothing is said.** A recolour of one outfit
  holds that outfit's names and no others; a pack made for the base game holds many more.
- What is said is *may look wrong*, never *is wrong* or *broken*. It never blocks a change, and has no diagnostic code.
- *They look fine* hides it for those two mods in that profile, until either mod is changed for another version.

A recolour for several outfit mods at once would still be reported wrongly. P3-19 counts how often, before the words
are settled.

### 4. It says what to do, and only offers an order that was tried
For each pair of mods, `OutfitOrder` tries two moves through the existing `ConflictScanner`, in memory: the winning mod
to just above the first outfit mod it splits, then each outfit mod to just below the winning mod. A move is offered only
if it

- leaves fewer split outfits and makes no new one, and
- changes no winner among files that could break quests (`SharedFileRank`).

If both pass, the one that changes fewer winners is offered. If neither does, it says so and offers nothing. Nothing
moves by itself: the button makes the same preview as dragging the mod, with *Apply* and *Undo* as today.

### 5. Where it shows, and the words
- **Arrange**, above the list, one amber card for each pair of mods:
  > **Some clothes may look wrong**
  > 4 outfits get their shape from Commoner Clothes and their colours from JB3. Colours made for another shape don't
  > line up. With JB3 above Commoner Clothes, each outfit keeps its own.
  > [Move JB3 up] They look fine

  With no order to offer: *No order sorts this out without changing something else. If they look wrong in the game, turn
  one of the two off.*
- **Who wins each file**: the colour's row adds *The shape of this outfit is from Commoner Clothes.* Here and in *Where
  mods overlap* a split outfit isn't shown as harmless, though other looks still are.
- **The preview** of turning a mod on or changing the order has one warning for each pair it would newly split, so a
  player who never opens Arrange hears of it. `mods plan` prints the same line.

`LoadOrderViewModel` already has its five dependencies. The cards get a view model of their own, over one new use case
that reads the library and its archives' names, and calls the two Core rules. The preview and `mods plan` use the same
use case.

### 6. A mod's tints that no list names are said on *About this mod*
A second pure rule, `UnlistedTints`, compares the names of a mod's `.tnt` override files, without extension or letter
case, with every entry `name` in the game's own copy, the mod's own and every active mod's. What is in none of them is
unlisted.

- A tint the game already lists is one the mod *replaces*, and is never reported. **So without the game's own copy
  nothing is said**, as a replaced colour couldn't be told from a new one.
- *About this mod* says it as a plain note, not a warning, since some tints may be for something other than character
  creation:
  > 30 colours in this mod aren't on character creation's list, so you can't pick them there. Its page may have a file
  > that lists them.

  The names are behind *Details*, and *Open the mod's page* is the link already there.
- Tints inside an archive aren't looked at.

### 7. DAORework offers to list eye colours, and the player says that is what they are
*List them as eye colours…* opens a sheet with the names, none ticked, and *Tick all*. The ones ticked are added to the
eye colours. This is a task of its own after §6, and is built only once P3-22 has seen it work in the real game.

**How this differs from what ADR-0025 rejected:**

| ADR-0025's reason | Here |
|---|---|
| It guesses from file name patterns | DAORework never decides what a tint is for. The player does, and a name is only ever copied. |
| It needs the base game's list from its archives | DAORework has read that list since ADR-0025 was amended on 2026-11-22. |

- **Never a list with only the new colours.** The game reads one copy, so a file naming 30 eyes would take every other
  hairstyle, face and colour away. If the active mods' copies together don't hold everything in the game's own, the
  game's own is the first copy combined. **That amends ADR-0025**, which says nothing from the game's copy is written or
  combined. The result stays on the player's PC, kept and deployed as every combined file is, and is never shipped,
  sent or put in a support bundle. If the game's own can't be read, listing isn't offered.
- **Through the combiner that exists.** The ticked names become one more copy, last in order, in the shape the game's
  own eye entries have. If those carry more than a `name`, listing isn't offered.
- **Kept like an option's pick** (ADR-0053 §4): with what is on in that profile, never in the mod. Turning the mod off
  takes its colours off the list, and *Undo* undoes it. It is previewed like any change.
- **Eyes only.** The game's `brow_stubble_colors` and `crew_cut_colors` run alongside `hair_colors`, entry for entry, so
  a hair colour added to one alone could put the three out of step. Other lists need their own check and an amendment.

### 8. Not before 0.10.0
Neither problem is new in 0.9.0, and both can be fixed by hand today. No code was written before this was accepted.

## Consequences
- The two problems the owner hit are said in plain words, with a way out, where the player already looks.
- DAORework starts to judge whether files *belong together*, not only who wins. It can be wrong, which is why it says
  *may*, can be dismissed and is counted on a real library first.
- A pack that replaces an outfit's whole texture set isn't reported, though it can look just as wrong: a good recolour
  for that mesh looks the same from outside.
- The profile's record gains the pairs dismissed and the colours listed. Both are optional: an older record reads as
  none, and P2.9-05 decides what an older DAORework does with a newer one.
- With §7, DAORework writes a file holding the game's own list for the first time, on the player's PC only.
- [VOICE.md](../VOICE.md) gains these words when they are built. Tests use made-up names and made-up files.

## The owner's choices
The owner took all five recommendations on 2026-12-31, which is what the text above says.

| # | Choice | Chosen | What the other way meant |
|---|---|---|---|
| 1 | Where split outfits are said | Arrange, *Who wins each file* and the preview (§5) | Without the preview, only players who open Arrange hear of it |
| 2 | *They look fine* (§3) | Yes, remembered for the two mods in that profile | The card stays as long as both mods are on |
| 3 | The button that moves the mod (§4) | Yes, ending in the usual preview | The card says which mod to move, and the player drags it |
| 4 | Listing eye colours (§7) | Yes, after the note and a check in the real game | Only the note (§6) is built, and ADR-0025 stays as it is |
| 5 | The game's own list as the base (§7) | Yes, on the player's PC only | Listing is offered only when active mods' copies already hold the whole list |

## Alternatives considered
- **Follow the real links**, `.msh` or `.mmh` to `.mao` to texture: exact where it can be read, but models are binary and
  wait for P3-01's GFF reader, and a mod that replaces a game outfit may leave the `.mao` in the game's archives. It can
  replace §2's name rule later without changing what the player sees.
- **Report any set with two winners**, mesh or not: on the base game's mesh, a retexture of only the colours is
  ordinary and looks right.
- **Report a whole set replaced over another mod's mesh:** can't be told from a recolour made for it.
- **Compare the pictures themselves:** a texture's layout can't be judged from its pixels without the mesh.
- **Always give a set to the mod whose mesh wins:** breaks *the lower one wins*, the one rule players learn.
- **Reorder by itself:** changes the game without being asked.
- **Work out a tint's list from its name** (`eye`, `har`, `skn`): the guess ADR-0025 rejected.
- **Write a `chargenmorphcfg.xml` into the mod:** a library mod is never changed (ADR-0012).
