# ADR-0059: The window kit, its frames

- **Status:** Proposed
- **Date:** 2026-12-08
- **Amends:** [ADR-0026](0026-workflow-first-layout.md) §4 (the frames are our own, drawn in Blender, and *Korcari*
  gets hairlines; its marks stay as [ADR-0052](0052-our-own-art.md) §6 says) and §5 (the Kenney pack goes, so no
  third-party art is left in the App)

## Context
ADR-0026 §4 gave the cards a double rule and Home's cards a stretched border from Kenney's *Fantasy UI Borders*
(§5, CC0). ADR-0052 then said DAORework draws its own art, in Blender, as grey masks laid in hard light over a
look's colour. Every mark, clip and backdrop since is ours; the window's own frames are still 1 px lines and one
borrowed border.

`ART-PASSES.md` Pass 29 made the frames: three studies (29a), the pick drawn for every piece (29b) and tested (29c),
all on the private *Pass 29 Frames* page. Along the way it found:
- `NineSliceFrame` stretches its edges today, so a long card's edge has a coarser grain than a short one's.
- An edge drawn as one image per repeat, each at its eased, fractional place, shows a seam of up to 35 levels in 255
  at every join. The same edge drawn as one tiled brush shows none (at most 0.3 levels over 72 joins).
- Any frame you can see is busier than a 1 px line: squinted, the Mods screen of 70 mods steps from pixel to pixel
  74 to 89% more than today's, 38% more at 60% strength, 19% at 40%.

No ADR says which piece wears which frame, how the window draws one, or what happens to the Kenney pack.

## Decision
1. **Two surfaces, six pieces, all from `art/blender/frames.blend`.**

   | Piece | Surface | Mask | Where |
   |---|---|---|---|
   | Card | gilt: a broad rule and a fine one, a lozenge in each corner | `frame-card@16` | every card, Home's included |
   | Panel | gilt: one rule, no corners | `frame-panel@16` | a panel inside a card, so it sits back |
   | Header's lower edge | gilt rules | `edge-header@6` | the header's bottom, across its width |
   | Divider | a fine gilt rule, a knot of two rings, a lozenge either side | `divider-knot@12`, `divider-rule@12` | under a page's title, in place of the rune divider |
   | Sheet | smith's iron: a forged strap, a plate and a rose-head nail at each corner | `frame-sheet@24` | every sheet (the preview sheet, ADR-0038) |
   | Change banner | smith's iron | `edge-change-banner@6` | the banner shown while a change is being made |

   - Gilt for what is always there, iron for what comes up for a moment (the owner's word, 2026-12-08).
   - Each mask is grey with alpha at 1x and 2x (`@2x`), like every mark (ADR-0052 §3). The window picks the pair by
     the display scale.
2. **Tinted by `Heading`, at full ornament opacity.**
   - Tinted by the look's `Heading`, as the Kenney border is today, and laid in hard light as ADR-0052 §3 says
     (alpha through `OpacityMask`, grey over the tint), so every look and every custom look (ADR-0017) recolours
     them.
   - At the theme's `OrnamentOpacity`: 1 in every look with a glow. The frames are not turned down to make the
     window calmer (the owner's word, 2026-12-08). The test is that the words stay what you read first, not that a
     squint is no busier.
   - *Korcari* (ornament opacity 0) draws no masks. Each frame, edge and divider is a 1 px hairline in its
     `BorderStrong`, 4.0:1 against `Surface` (ADR-0016's 3:1 for a control's edge).
3. **Corners as drawn, edges repeated whole.**
   - A frame is a nine-slice: its four corners drawn as they are, and between them one period of each edge,
     repeated along it. A frame's mask is three corners wide and tall: corner, period, corner.
   - The period repeats in whole periods, eased to fit the length (CSS's `border-image: round`), never stretched
     and never cut short.
   - Each edge is drawn as one tiled brush across its whole length, never one image per repeat.
   - An edge piece repeats its one period across the width. The divider draws its knot at the middle and repeats its
     rule out either side.
4. **The export checks every repeat.** `export_frames.py`, run by `export_all.py`, stops if a period's last column
   meets its first worse than its own neighbouring columns meet each other, by more than the backdrops' limit
   (ADR-0058 §3). The 14 masks weigh 39 KB.
5. **The Kenney pack goes** with P2.11-04: `Assets/Kenney/`, its licence file, and its line in
   `THIRD-PARTY-NOTICES.md`. ADR-0026 §5's rules for third-party art still hold for anything added later.
6. **Passes 30 and 31 add to this ADR** (the controls and their states; the page emblems and icons) before it is
   accepted, so the kit is decided once.

## Consequences
- The window's frames become ours, in the same light and materials as the marks, and the App ships no third-party
  art. `scripts/publish-release.ps1` stops copying `Kenney-License.txt` into the release zip, and the App's project
  file stops including `Assets/Kenney/`.
- Every page's screenshot changes when P2.11-04 lands.
- App, when P2.11-04 takes this:
  - `NineSliceFrame` gains a tile mode (whole repeats, eased, one tiled brush per edge) and picks 1x or 2x by the
    display scale; `Card` and the sheets use it, and the edge and divider pieces get a control or template each;
  - the masks join the asset manifest and its test (P2.10-08): grey with alpha, a 1x/2x pair;
  - headless tests: no seam at 100, 150 and 200%, and *Korcari* draws hairlines, no masks.
- Art: `materials.blend`'s *Smith's iron* gains *Dents follow the Coordinates* (0 keeps every piece as before; the
  kit's repeating iron sets 1). `frames.blend`, `export_frames.py` and the six entries in `audit_build.py` are kept
  with the rest of the set.
- The window is busier than ADR-0050's calm one. That the words stay what you read first is how M10, the whole
  window's mock pass, judges it.
- No App code is written until a roadmap task takes this.

## Alternatives considered
- **Keep the Kenney border:** one borrowed piece, stretched, in a set otherwise ours, and it covers only Home.
- **Vector frames only, as today:** calm, but plain beside the marks, and the owner asked for a window that delights.
- **Stretched edges, as `NineSliceFrame` does now:** a long card's grain coarsens, and the iron's dents smear.
- **Stitched leather** (29a's third study): the owner chose gilt and iron. It stays in git history.
- **Iron on the change banner traded for gilt:** asked in 29b; the owner kept the iron.
- **Frames at 60% or 40% strength:** a calmer squint, but the owner chose full strength.
- **One image per repeat:** a seam at every join, at every scale.
