# The art guide

How to make a piece that belongs with the others. These are the rules the art passes found, on one page;
[ART-NOTES.md](ART-NOTES.md) says how each `.blend` is built, [ART-PASSES.md](ART-PASSES.md) how each rule was reached.

## The idea
A well-kept book, or a smith's work: things somebody made by hand, in gilt, iron, oak, horn and linen. It stays calm.
The words and buttons are what a player reads first, and nobody has to look at a piece to use the app.

- **Nothing from Dragon Age**, nothing traced, and no pack whose licence forbids it
  ([ADR-0026](../../docs/adr/0026-workflow-first-layout.md) §5). Real history is our source: how a lantern, a key or a
  shield was really made is nobody's game.
- **The owner shapes the art.** Offer a starter and two or three ways to go; the pick is theirs.

## Every piece ([ADR-0052](../../docs/adr/0052-our-own-art.md))
- **Grey, on nothing.** The app brings the colour, so a colour in the material is lost. Two materials can look
  different only by light, roughness and pattern: iron is smooth with sharp highlights, oak is matte with grain.
- **Lit from the top left** (the band from above), by `rig.blend`, linked and never copied.
- **Shared surfaces from `materials.blend`**: the iron, the oak's adze marks, the rose-head nail. A surface joins it
  when a second piece needs it ([ADR-0056](../../docs/adr/0056-one-makers-materials.md)).
- **It says its word by shape alone, at the size it shows at** (24 px for a mark, 16 for an icon). If two pieces can't
  be told apart when you squint, change a shape, not the shading.
- **What's behind and what's on it contrast**: pale oak under blackened iron. What one smith would make for both, such
  as the nails, stays the same.
- **Sizes in step**: two sizes of nail, 0.026 for edging and 0.036 for a strap. Don't add a third.
- **Light means good.** On the headlines and the Mods tiles, what lets you play is lit (door, lantern, candle), and
  what asks something of you isn't. No other piece is lit to mean something, so a wheel or a brazier stays unlit.
- **Red means danger**, and only the app gives it. Don't plan a piece around being red.
- **The words say it too.** A piece never carries a meaning alone.

## Which drawing shows
| Drawing | When | What's in it |
|---|---|---|
| Big | 48 px and up | everything: planks, nails, wear |
| Small | below 48 | a plain body, so the mark is the clearest thing; mark detail with `Fine detail` to leave it out |
| Bare | *Korcari*, flat | the mark with no body; `Hole when bare` cuts an opening out of it |

- **Realism lives in the big drawing and in the motion.** If detail makes the small one read worse, it goes.
- Nothing thinner than a pixel at the largest size it shows.
- Each drawing has a triangle budget (ART-NOTES.md, *Built properly*); the export stops if it's over.

## Things that move ([ADR-0057](../../docs/adr/0057-motion.md))
- **Something happened, so it moves, once, then rests.** `-arrive` ends on the still; `-undo` is a change taken back.
  At most 1.5 seconds, 12 frames a second, 48 frames. *Play*'s doors are the one exception, at 2.6.
- **Only what's alive by nature loops** (`-idle`): a flame, cloth. At least 3 seconds, one on screen at a time, never in
  a list or a sheet.
- **One property drives each clip** (*Open*, *Lit*, *Struck*, *Wind*), and at its rest value the render is the still,
  exactly.
- **The still always wins**: motion off, *Korcari*, or the window in the background. So it must be a good picture.
- A strip is at most 400 KB at 2x. Over it? Fewer frames or a smaller size, not a bigger limit.

## The window's own parts ([ADR-0059, the window kit](../../docs/adr/0059-the-window-kit.md))
- **Gilt for what's always there** (cards, the header, tabs); **iron for what comes up for a moment** (sheets, the
  change banner). A control follows the frame it's in.
- **Corners as drawn, edges repeated whole**, never stretched or cut. The export checks that an edge meets itself.
- **A state is never colour alone**: pointed at, it glows; pressed, its edge turns half round, as if pushed in. Nothing
  moves, so turning motion off loses no state. The keyboard's ring is the app's, never art.
- **Emblems and icons are gilt wire**, always beside a word.
- *Korcari* draws lines in place of all of it.
- **A backdrop** is behind the header only, three layers that drift, and it never costs the words their contrast
  ([ADR-0058](../../docs/adr/0058-a-backdrop-for-each-look.md)).

## Adding a piece
1. **Say what it's for**: the moment it shows, its size, and the word beside it. No such moment, no piece.
2. **Sketch it at its smallest size**, two or three ways, and let the owner pick.
3. **Build it in the `.blend` it belongs to**, from the starter nearest it, linking the light and the surfaces. Back the
   file up first, as `<name>.before-<pass>.blend` (git ignores it).
4. **Name it in `export_all.py`** (`MARKS`, `PLACES`, `CLIPS` or `IDLES`), only at the sizes it shows, and give it a
   budget in `audit_build.py`.
5. **Close Blender and export**: `blender -b --factory-startup --python-exit-code 1 --python export_all.py`. Never two
   Blenders at once, as renders can come out wrong with no error.
6. **See it in the window**: add it to `masks()` in [`art/mock/build_mock.py`](../mock/README.md) and draw it with
   `ink(...)`.
7. **Check it** in every look and a custom one, in *Korcari*, at 100, 150 and 200%, with motion off, and squinted at.
8. **Put a sheet in the PR**: the masks, tinted, at their real sizes, in every look. Record the pass in ART-PASSES.md.

## Files
A mask is `<piece>@<size>.png` and `@<size>@2x.png`, the size in device-independent pixels, with `-arrive`, `-idle` or
`-undo` after it for a clip, and `-bare` in the piece's name for *Korcari*'s. It's grey with alpha: alpha is the shape;
grey is the light, where 50% leaves the look's colour as it is. `export/` and `renders/` are never committed; the app
keeps its own copies, at only the sizes it draws.
