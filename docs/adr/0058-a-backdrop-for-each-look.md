# ADR-0058: A backdrop for each look, behind the header

- **Status:** Accepted (by the owner, 2026-12-14)
- **Date:** 2026-12-01
- **Amends:** [ADR-0017](0017-custom-looks.md) (the header is no longer plain `Surface`, and DAORework now draws art
  of its own there), [ADR-0052](0052-our-own-art.md) (the tooled-leather band no longer goes behind the header) and
  [ADR-0057](0057-motion.md) §2 and §6 (a backdrop drifts as still layers, not as a strip)

## Context
`ART-PASSES.md` plans a backdrop for each look behind the header: mist at a forest's edge for *Witch of the Wilds*,
embers for *Blood and Shadow*, wisps for *The Fade*, none for *Korcari*. It should drift slowly, and a custom look's
own background picture should replace it. The test is that the header's words and *Play* stay the first thing you
read.

Pass 22 made these scenes as studies in `atmosphere.blend` and found that a backdrop can't move the way ADR-0057
moves a piece:
- as a strip of frames, each loop weighs 8 to 20 MB even at 1x, against ADR-0057's 400 KB at 2x;
- ADR-0057 §2 keeps loops for a flame or cloth, at most one on screen.

No ADR says:
- where a backdrop is drawn, or how it keeps the header readable;
- how it moves, and how that fits ADR-0057's rules;
- how it meets ADR-0017's custom looks, which today keep the header opaque and ship no pictures.

## Decision
1. **Behind the header only.**
   - The header is the band at the top with the profile and *Play*. Nothing is drawn behind a card, a list or a mark.
   - *Witch of the Wilds*, *Blood and Shadow* and *The Fade* each have one. *Korcari* has none.
   - A custom look (ADR-0017) without a picture shows its base theme's backdrop, tinted with its own colours. A look
     with a background picture shows none: the picture is that look's backdrop.
   - It takes the place `ART-NOTES.md` gave the tooled-leather band (`band.blend`, Pass 11), which no roadmap task
     has used yet. A header shows one or the other, never both. The band waits for a roadmap task to give it another
     place.
2. **Three still layers: far, near and the air.**
   - Each layer is a grey mask with alpha, like every mark (ADR-0052 §3). It is laid with hard light over one of the
     look's colours and drawn over the header's `Surface` at a strength below 1.
   - Each layer is one tile, 1024 by 64 (2048 by 128 at 2x). It repeats sideways without a seam, so it covers any
     window width.
   - The band sits at the bottom of the header. Above it is clear sky, so a header made taller by a status line shows
     more plain `Surface`. A header shorter than 64 (about 57 with no status line) cuts the band's top off; at the 104
     the owner chose for the new window (2026-12-09, [MOCK-PASSES.md](../MOCK-PASSES.md) M1) all of it shows.
   - The layers, bottom to top, with their colours and strengths. At these strengths every built-in look keeps its
     header's words at 4.5:1 or better without the check in 5 stepping in:

     | Look | Far | The air | Near |
     |---|---|---|---|
     | Witch of the Wilds | firs, `AccentSecondary`, 0.18 | mist lying low, `TextSecondary`, 0.22 | nearer firs, `Background`, 0.7 |
     | Blood and Shadow | a burning keep and its smoke, `AccentText`, 0.6 | embers, `AccentText`, 0.9 | rubble, `Background`, 0.8 |
     | The Fade | far islands, `Border`, 0.6 | wisps, `AccentText`, 0.6 | nearer islands, `Background`, 0.8 |

   - No layer uses a danger colour, so red still means danger (ADR-0016).
3. **The app drifts the layers; there are no frames.**
   - Each layer slides sideways at its own slow speed, the near layer faster than the far one: 2, 4 and 6 px a
     second at 1x for far, near and the air. Embers rise at 6 px a second, drifting 1.5 px sideways, and repeat upward
     too, faded in at the band's bottom and out at its top or the header's, whichever is lower.
   - The tiles repeat, so the drift has no seam and no end. No layer takes less than 2 minutes to pass its own width.
   - Rendered from `atmosphere.blend` in Blender and exported by `export_all.py` as
     `backdrop-<look>-<layer>@64.png` and `@64@2x.png`, where `<look>` is `witch`, `blood` or `fade` and `<layer>` is
     `far`, `near` or `air`.
   - The export stops if a tile doesn't meet itself at its sideways seam. The embers' upward repeat is right by
     construction (the tile is drawn a band above and below), not checked.
4. **It follows ADR-0057's rules for motion.**
   - The still wins whenever ADR-0057 §3 says so: Windows' *Animation effects* off, *Motion: Off*, *Korcari*, and a
     window in the background. The still is every layer at its start.
   - The drift counts as ADR-0057 §2's one loop on screen. While a clip or another loop plays, the backdrop eases to
     a stop within half a second and holds, then drifts on when it ends.
   - It never carries meaning (ADR-0057 §7).
5. **The header stays readable** (ADR-0017's rule for text over a picture).
   - When the look changes, the app measures the brightest part of the backdrop as drawn (the 98th percentile of its
     luminance, all three layers together).
   - If `TextPrimary`, `TextSecondary` or the status line's `AccentSecondaryText` would fall below 4.5:1 over it, or the
     emblem's `Heading` below 3:1, the app lowers every layer's strength together until they don't.
   - While a status line shows an error, `DangerText` must keep 4.5:1 too, so the band eases down further for as long
     as the error shows (for the built-in looks to 70%, 88% and 64% of their strengths, Witch, Blood and Fade) and
     comes back when it clears. A quieter band behind an error also helps the error stand out.
     As built (2026-12-15): measured on what the App draws, 71%, 98% and 87%. The band changes at once rather than
     easing, so the error can be read straight away. The far layer, and the air where it doesn't rise, also fade out
     toward the band's top, so nothing ends in a line under the clear sky.
   - The controls keep their own backgrounds, so the profile box, *Create* and *Play* read as they do now.
6. **A budget.** A look's three layers at 2x come to at most 600 KB. Only the shown look's layers are decoded (about
   3 MB at 2x) and they're freed when the look changes.

## Consequences
- The header becomes the one place each look shows its world. The rest of the window stays as calm as ADR-0050 made it.
- With *Ready to play* on Home, the headline's flame is the loop on screen, so the backdrop holds still there. It
  drifts on the other pages, and on Home when nothing else moves.
- Art: `atmosphere.blend` gains `backdrop_kit.py`, `build_backdrops.py` and `render_backdrops.py`. `export_all.py`
  renders the backdrops and calls `export_backdrops.py`. `ART-PASSES.md` records each change.
- App, after a roadmap task takes this:
  - one control in the header that tiles, tints and drifts the layers, using ADR-0057's player rules and ADR-0017's
    contrast check;
  - headless tests: the still with motion off, no backdrop for *Korcari* or a look with a picture, every layer tiles
    to its own width, and the strength falls until text keeps 4.5:1.
- When a roadmap task takes this, the App gains 18 PNGs, about 1.6 MB at 1x and 2x together (Pass 26 measured 511,
  466 and 320 KB a look at 2x). As built: 1.1 MB, and 340, 308 and 211 KB (Witch, Blood and Fade).
- No App code is written until a roadmap task takes this.

## Alternatives considered
- **A strip of frames, as ADR-0057 draws a loop:** 8 to 20 MB a loop at 1x (Pass 22), and it would have to be
  at least 8 seconds of frames to drift slowly.
- **A video:** ADR-0057 already turned it down. Avalonia has no player built in, and a video can't be retinted.
- **One still picture, no drift:** cheap and calm, but the owner asked for a backdrop that lives.
- **Behind the whole window:** the page would read over moving art, and ADR-0050 keeps lists and cards calm.
- **Drifting alongside the headline's loop:** two things moving at once on Home, against ADR-0057 §2.
- **Full-colour paintings per look:** a custom look's colours couldn't recolour them (ADR-0052 §3).
- **The leather band behind the header, with no backdrop:** made and ready, but it's one surface in every look, and
  the owner asked for each look's own world.
