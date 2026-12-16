# ADR-0067: The window kit: frames, controls, emblems and icons

- **Status:** Accepted (by the owner, 2026-12-14)
- **Date:** 2026-12-08
- **Amends:** [ADR-0026](0026-workflow-first-layout.md) §4 (the frames, the controls' edges, the page emblems and
  the small icons are our own, drawn in Blender, and *Korcari* gets hairlines and lines; its marks stay as
  [ADR-0052](0052-our-own-art.md) §6 says) and §5 (the Kenney pack goes, so no third-party art is left in the App)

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

Pass 30 made the controls the same way: three ways to dress them (30a), the pick drawn for every control (30b) and
tested (30c), on the private *Pass 30 Controls* page. Along the way it found:
- A gilt rule looks much the same turned half round, so pressed, drawn as the edge turned, is told apart from being
  pointed at (where every press starts) but hardly from at rest. Iron shows it a little more.
- *Blood and Shadow*'s pointed-at colour (`FocusGlow`, #D4A86A) is within a CIELAB delta E of 5 of its `Heading`
  (#C9A96E), so a gilt edge that only changes colour when pointed at shows nothing there.
- A solid face of iron as wide as the scrollbar's thumb shades in a slow wave that doesn't repeat with its surface,
  so its repeats meet with a step; a strap, as narrow as the frames' iron, repeats cleanly.

Pass 31 drew an emblem for each tab and the window's small icons: three ways (31a), the pick drawn for every one
(31b) and tested (31c), on the private *Pass 31 Emblems and Icons* page. Along the way it found:
- A 1.5 px wire shown flat, as *Korcari* shows a mask, has soft edges along its slopes: at 100% four icons kept 3:1
  along only 80 to 86% of their line. With the drawn light, in every other look, all kept it along 98% or more.
- Today's information, error and minus icons share one round outline (0.60 to 0.81 of their ink in common), and so
  did their redrawn ones; today's lock and shield share 0.57.

No ADR says which piece wears which frame, how the window draws one, how its controls are dressed and show their
states, what the tabs and icons look like, or what happens to the Kenney pack.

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
6. **Each control follows its frame** (the owner's word, 2026-12-08): gilt on a card and everywhere else in the
   window, iron on a sheet and the change banner. Each is drawn in both, `<control>-gilt` and `-iron`, at today's size.

   | Control | Drawn | Mask (at 100%) | Tinted by |
   |---|---|---|---|
   | Main button | two rules | `button-main-*@8` | `Heading` |
   | Plain button | one rule | `button-*@8` | `Heading` |
   | Danger button | the plain button's rule | `button-*@8` | `DangerText` |
   | Quiet button | no edge | none | (its words, as today) |
   | Text field, dropdown | the plain button's rule turned half round, so it reads as sunk in; the dropdown adds a chevron | `button-*@8`, `chevron-*@10` | `BorderStrong`; the chevron `Heading` |
   | Switch | a groove and a rose-cut gem for its knob | `switch-groove-*@26`, `switch-knob-*@18` | groove `Heading` on, `BorderStrong` off; knob `AccentText` on, `TextSecondary` off |
   | Check box | a box and a wire tick | `check-box-*@20`, `check-tick-*@20` | box as the groove; tick `Heading` |
   | Radio button | a ring and, chosen, a smooth stone | `radio-ring-*@20`, `radio-dot@8` | ring as the groove; stone `AccentText` |
   | Open tab | a marker under its word: a rule with a lozenge | `tab-*-knot@8`, `tab-*-rule@8` | `Heading` |
   | Scrollbar's thumb | a gilt rod; in iron, a strap round the raised surface the window fills | `scroll-thumb-*@8` | `Heading` |
   | Progress band | a groove round the fill | `progress-*@8` | `Heading` |

   - Cut as the window draws them: buttons as frames are (8 px corners, the 8 px between repeated as §3 says), the
     tab's marker as the divider is, the thumb and the groove as three-slices (two ends and the 8 px between, along the
     longer side), the rest whole at their one size. The radio button's stone is the same in both.
7. **The states.**
   - *Pointed at*: the edge is tinted `FocusGlow` and every control glows (`GlowShadow`), not only the buttons and
     the switch, so being pointed at never rests on the tint alone.
   - *Pressed*: the drawn edge, groove or box turned half round, so its light comes from below and it reads as pushed
     in; the fill darkens too.
   - *The keyboard on it*: the window's own 2 px ring, as today (ADR-0016's 3:1), never art.
   - *Can't be used*: faded to 0.55, as today. *On* and *off*: the tints in §6, and the switch's words stay beside it.
   - No state moves, so turning motion off changes none.
   - *Korcari* draws no masks for the controls either: they keep today's lines.
8. **The test the controls passed** (30c): every look at 100, 150 and 200%, each control in each state measured
   against today's. Two states are told apart when the area whose colour changes at a glance (delta E 10 or more) is
   at least a ring 1 px thick round the control; the keyboard's ring is held to WCAG 2.4.13. The kit tells states
   apart at least as well as today wherever today does, and red shows only on danger. The controls are 50 more masks,
   75 KB, checked by the same export as the frames.
9. **The page emblems and small icons are wrought** (the owner's word, 2026-12-08): round gilt wire, as the check
   box's tick, its fills thin plates. Each is drawn once, on its grid, and brought down to each size it shows at.

   | Drawing | Drawn | Masks (at 100%) | Tinted by |
   |---|---|---|---|
   | Home, Mods, Fixes, Saves, History, Settings | a hall's gable, a book with a clasp, a hammer over an anvil, a coffer, an hourglass, a cogwheel, on 32 px | `emblem-<name>@20` (a tab), `@32` (beside a page's title) | in a tab, its word's colour (`TextSecondary`, the open tab's `Heading`); beside a title, `Heading` |
   | information, warning, error, done | today's four, redrawn | `icon-<name>@16`, `@20` | as today (`Status.axaml`): `AccentText`, `Warning`, `DangerText`, `Success` |
   | lock, shield, move, minus | today's four, redrawn; minus a bare bar, no longer in a ring | `icon-<name>@16`, `@20` | `TextSecondary`, whatever row it stands in (today only the looks' test sample draws shield, move and minus, tinted by its rows, minus red) |
   | search, filter, sort, undo, opens outside, folder, close | new, on 16 px | `icon-<name>@16`, `@20` | `TextSecondary` |

   - Every tab keeps its word. An emblem has no name of its own, so a screen reader reads the word alone.
   - Red shows only for an error.
   - *Korcari* draws each emblem and icon as crisp lines, from the same drawing, not its mask: shown flat, the wire's
     soft edges fall under 3:1. Its controls keep today's lines too (§7).
   - The header's feather is not one of these; M1, the shell's mock pass, settles the header.
10. **The test the emblems and icons passed** (31c): each at each of its sizes, in the colour and on the surface it
    shows on, in every look and a custom one, at 100, 150 and 200%. Each reads: along the same drawing as crisp
    lines, the drawing keeps a pixel at 3:1 against its surface (WCAG 1.4.11), or its colour's own contrast where that
    is less, within a pixel's reach for at least 90% of its length; all 720 kept it along 98% or more. No two emblems,
    and no two icons but information and error (a round pair, as today's), share more of their ink than they don't.
    They are 84 more masks, 146 KB, checked by the same export as the frames.

## Consequences
- The window's frames become ours, in the same light and materials as the marks, and the App ships no third-party
  art. `scripts/publish-release.ps1` stops copying `Kenney-License.txt` into the release zip, and the App's project
  file stops including `Assets/Kenney/`.
- Every page's screenshot changes when P2.11-04 lands, and again with P2.11-05 and P2.11-06.
- App, when P2.11-04 takes this:
  - `NineSliceFrame` gains a tile mode (whole repeats, eased, one tiled brush per edge) and picks 1x or 2x by the
    display scale; `Card` and the sheets use it, and the edge and divider pieces get a control or template each;
  - the masks join the asset manifest and its test (P2.10-08): grey with alpha, a 1x/2x pair;
  - headless tests: no seam at 100, 150 and 200%, and *Korcari* draws hairlines, no masks.
  - As built (2026-12-15): not a tiled brush, but one strip per edge, its period copied end to end, lit once in the
    look's colour and shared by every frame. Avalonia can't blend a tiled brush, makes it anew at every drawing, and
    leaves a gap in each tile at a scale such as 110%. A strip holds 128 repeats at most, and a longer edge's strips
    meet on a whole screen pixel. Also measured at 110, 125 and 135%.
- App, when P2.11-05 takes this: each control's template draws its masks (a nine-slice, the divider's knot and rule,
  or a three-slice, which `NineSliceFrame` gains), turns its edge half round when pressed, and glows when pointed at;
  a headless test held to 30c's bar (§8) for being pointed at, pressed from pointed at, the keyboard's ring and
  can't be used, in every look with art; *Korcari*, which draws none, is held to today's values.
  - As built (2026-12-15): the styles replace each of Fluent's templates and keep its part names, so Fluent still runs
    the states. Pressed puts the glow out and gives the edge its resting colour back, as 30c's page drew it, or it
    fails the bar. The keyboard's ring stands 2 px clear of the control: over the gilt, where Fluent draws it, it
    falls under 3:1. The three-slice is a class of its own, `ThreeSlice`. A thumb at rest is no longer squeezed to a
    line. Fluent's shrink of a pressed button is gone in every look, *Korcari* too, as no state moves. It was all that
    showed its main button, its danger button and its switches pressed, so there their fill changes instead. What
    scrolls keeps 4 px round a focused control for its ring, and a preview's words stop short of the scrollbar's rod.
- App, when P2.11-06 takes this: each tab draws its emblem left of its word, a page's title its emblem at 32, and
  the `PathIcon`s drawn from `Shared.axaml`'s eight `Icon*` geometries draw the masks instead, picking 1x or 2x by
  the display scale. *Korcari* draws the same drawings as lines: the export gains writing them as path data from
  the lists in `rig_emblems.py`, so the lines and the masks can't drift apart. A headless test held to 31c's bar
  (§10).
  - As built (2026-12-15): one control, `KitDrawing`, in the colour of the words it stands with. The drawing's soft
    edges cover twice, as if laid down twice over: 31c's page drew them so, by the way a browser blends inside a group,
    and drawn once the warning kept only 79% of its lines at 100%, under the bar of 90%. `export_lines.py` writes the
    lines as `lines.txt`, and `copy_to_app.py` copies the App's share. Shield, move and minus are let go until something
    in the window shows them.
- Art: `materials.blend`'s *Smith's iron* gains *Dents follow the Coordinates*, which moves its dents and its fine
  grain (0 keeps every piece as before; the kit's repeating iron sets 1). `frames.blend` (its frames, controls,
  emblems and icons, built by `rig_frames.py`, `rig_controls.py` and `rig_emblems.py`), `export_frames.py` and
  `audit_build.py`'s check of every piece in it are kept with the rest of the set.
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
- **Controls inlaid** (30a: today's lines, only the jewels drawn), **all gilt-edged** or **all iron-bound**: the owner
  chose each control following its frame.
- **Pressed as a darker fill alone:** the owner kept the edge turned half round; the fill darkens as well.
- **One jewel for both the switch and the radio button:** the owner kept a cut gem and a smooth stone.
- **Today's plain line for text fields and dropdowns, and a plain scrollbar thumb:** the owner kept them drawn.
- **A solid iron thumb:** its repeats met with a step.
- **Being pointed at shown by the tint alone:** in *Blood and Shadow* it showed nothing.
- **Emblems and icons cast** (a bolder relief) **or emblems on iron medallions with plain line icons** (31a): the
  owner chose wrought, for both.
- **A lighter drawing of each emblem for the tabs' 20 px:** the 32 px drawing brought down reads.
- **The plain icons in gold:** the owner kept the quieter text colour.
- **Minus in a ring, as today:** it shared the information icon's outline.
- **Korcari showing the emblems and icons flat, as it shows the marks:** under 3:1 along their slopes at 100%.
