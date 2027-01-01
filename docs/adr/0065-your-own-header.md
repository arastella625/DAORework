# ADR-0065: Your own header

- **Status:** Accepted (by the owner, 2026-12-14)
- **Date:** 2026-12-09
- **Amends:** [ADR-0058](0058-a-backdrop-for-each-look.md) §1 (the player can choose what's behind the header) and §5
  (a picture of their own fades behind the words, not over the whole band)
- **Amended:** 2026-12-31, by the owner: §3 (*ground*) and §7 (the starter is the sleeping dragon)

## Context
The owner would like players to put their own animation behind the header, made in Aseprite, in place of the look's
backdrop ([ADR-0058](0058-a-backdrop-for-each-look.md)), and wants it in 1.0 (2026-12-09). ADR-0058 fixes what the
header draws, and [ADR-0017](0017-custom-looks.md) covers a picture behind the window but not behind the header, and
nothing that moves. The mock ([MOCK-PASSES.md](../MOCK-PASSES.md), M0) shows it working.

## Decision
1. **One choice in Settings › *Header***: *The look's own* (the default), *Your own* or *Nothing*. It's one
   preference, kept with the others, not per look or per profile. *Korcari* keeps its header plain whatever is chosen.
2. **It takes the Aseprite file itself** (`.aseprite` or `.ase`), a GIF or a PNG, chosen or dropped on the card.
   - At most 4 MB, 2048 by 64 pixels, 64 frames, and 32 million pixels over all its layers and frames. It's drawn
     larger by whole numbers, never smoothed.
   - The app copies it into its own data folder and never changes or reads the original again.
   - A file it can't read, or one past a limit, returns a failure with its own diagnostic code and changes nothing:
     the header stays as it was. A layer it can't draw (a tilemap) is named, with what to do in Aseprite.
   - A hidden or reference layer isn't drawn. Blend modes, a group's opacity and cels moved out of their layer's order
     aren't followed.
   - The file comes from anywhere, so every length in it is checked against what's left of the file, and a picture's
     pixels are unpacked only up to the size its width and height call for.
   - No new package: .NET unpacks Aseprite's pixels, and Skia, which Avalonia already brings, reads GIF and PNG.
3. **A layer's name says how it moves.** Layers named *far*, *near* and *air* repeat sideways and drift at ADR-0058
   §3's speeds. *(Amended 2026-12-31: one named *ground* repeats sideways too, so it covers any width, and stays where
   it is, lined up with the middle.)* Any other stays in the middle, once. Frames play at the file's own timing. A GIF
   or PNG drifts as *near*.
4. **Its colours** are the picture's own, or the look's: its greys laid in hard light over `Heading`, as our own art is
   (ADR-0052 §3).
5. **ADR-0058's rules for motion hold**: its first frame whenever the still wins, and it eases to a stop while a clip or
   another loop plays.
6. **The words stay readable.** The app measures the whole band as ADR-0058 §5 says, in its brightest frame, and fades
   the picture behind the header's words, and behind a status line while one shows, until they pass. The rest shows as
   painted, as the controls keep their own backgrounds.
7. **A starter** comes with the app, saved from the same card, to open in Aseprite and paint over. The mock's
   (`art/mock/starter/`) stands in until the owner has drawn one. *(Amended 2026-12-31: the owner drew it, a sleeping
   dragon that wakes now and then, `art/header/sleeping-ridge.aseprite`. The dragon and the ground stay put while the
   hills and the specks drift past. It sleeps 30, 50, 40 and 60 seconds between wakings, at the file's own timing. Each
   look keeps its own backdrop until the player asks for this one.)*

## Consequences
- A new reader for Aseprite's format in Infrastructure, with tests on files cut short, oversized and lying about their
  lengths. P2.11-15 builds it, after P2.11-03's backdrop.
- Someone's picture can clash with a look. That's theirs to choose, and *The look's own* is one click away.
- Pictures from a game's art are the player's own business on their computer; DAORework ships and shares none. A support
  bundle never holds it, or its name (ADR-0017).

## Alternatives considered
- **A sprite sheet with its JSON**: two files and an export, where the file they already have will do.
- **A package that reads Aseprite files**: a dependency and its licence for about a hundred lines.
- **Kept in each custom look**: a built-in look can't be changed, so trying a header would mean making a look first.
- **The dragon as a look's own backdrop** (2026-12-31): a look's art is grey so every look can colour it (ADR-0052 §3),
  and ADR-0058 turned down full-colour paintings. As the starter it keeps its colours, in any look but *Korcari*.
- **Letting the dragon drift as *near*** (2026-12-31): it would slide across the window every four minutes.
- **Fading the whole band**: the mock did at first, and dimmed the art to 35% to clear one word.
