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
- **Lit from the top left** (the band from above), by `rig.blend`, linked and never copied. A backdrop's scene has a
  light of its own, from the same side.
- **Made as it was really made**: a door is planks on ledges, a lantern's panes are horn, a crest is wool sewn on linen
  (ART-PASSES.md, Pass 17).
- **Shared surfaces from `materials.blend`**: the iron, the oak's adze marks, the rose-head nail. A surface joins it
  when a second piece needs it ([ADR-0056](../../docs/adr/0056-one-makers-materials.md)).
- **It says its word by shape alone, at the size it shows at** (24 px for a mark, 16 for an icon). If two pieces can't
  be told apart when you squint, change a shape, not the shading.
- **What's behind and what's on it contrast**: pale oak under blackened iron. What one smith would make for both, such
  as the nails, stays the same.
- **Sizes in step**, on the marks: two sizes of nail, 0.026 for edging and 0.036 for a strap, and one thin stroke,
  0.014, for hinge straps and bars.
- **Light means good.** On the headlines, the Mods tiles and the first run's Hall, what's right is lit (door, lantern,
  candle), and what asks something of you isn't. No other piece is lit to mean something, so a crest's wheel isn't.
- **Red means danger**, and only the app gives it. Don't plan a piece around being red.
- **The words say it too.** A piece never carries a meaning alone.

## Which drawing of a mark shows
| Drawing | When | What's in it |
|---|---|---|
| Big | 48 px and up | everything: planks, nails, wear |
| Small | below 48 | a plain body, so the mark is the clearest thing; mark detail with `Fine detail` to leave it out |
| Bare | *Korcari*, flat | the mark with no body; `Hole when bare` cuts an opening out of it |

- **Realism lives in the big drawing and in the motion.** If detail makes the small one read worse, it goes.
- A picture, for an empty place or beside a row, has one drawing, and *Korcari* shows its words alone.
- Nothing thinner than a pixel at the largest size it shows.
- Each drawing has a triangle budget (`audit_build.py`); the export stops if it's over.

## Things that move ([ADR-0057](../../docs/adr/0057-motion.md))
- **Something happened, so it moves, once, then rests.** `-arrive` ends on the still; `-undo` is a change taken back.
  At most 1.5 seconds, at 12 frames a second. *Play*'s moment is longer, 2.6, but its clip isn't: it rests on its still.
- **Only what's alive by nature loops** (`-idle`): a flame, cloth. 3 to 4 seconds (48 frames at most), one on screen
  at a time, never in a list or a sheet.
- **One property drives each clip** (*Shut*, *Unlit*, *Raised*, *Wind*), and at its rest value, 0, the render is the
  still, exactly.
- **The still always wins**: motion off, *Korcari*, or the window in the background. So it must be a good picture.
- A strip is at most 400 KB at 2x. Over it? Fewer frames or a smaller size, not a bigger limit.

## The window's own parts ([ADR-0067, the window kit](../../docs/adr/0067-the-window-kit.md))
- **Gilt for what's always there** (cards, the header, tabs); **iron for what comes up for a moment** (sheets, the
  change banner). A control follows the frame it's in.
- **Corners as drawn, edges repeated whole**, never stretched or cut. The export checks that an edge meets itself.
- **A state is never colour alone**: pointed at, it glows; pressed, its edge turns half round, as if pushed in. Nothing
  moves, so turning motion off loses no state. The keyboard's ring is the app's, never art.
- **Emblems and icons are gilt wire.** A tab's emblem always keeps its word beside it.
- *Korcari* draws lines in place of all of it.
- **A backdrop** is behind the header only, three layers that drift, and it never costs the words their contrast
  ([ADR-0058](../../docs/adr/0058-a-backdrop-for-each-look.md)).

## Adding a piece
1. **Say what it's for**: the moment it shows, its size, and the word beside it. No such moment, no piece.
2. **Sketch it at its smallest size**, two or three ways, and let the owner pick.
3. **Build it in the `.blend` it belongs to**, in Blender 5.3 or later, linking the light and the surfaces. Back the
   file up first, as `<name>.before-<pass>.blend` (git ignores it).
   - A mark or a picture goes in `marks.blend`, as a collection in the starter nearest it; a part of the window in
     `frames.blend`; a backdrop's layer in `atmosphere.blend`.
   - Many pieces are made by a text in the file, such as `rig_emblems.py`. Change its numbers there: run again, it
     undoes what was moved by hand.
4. **Name it in the export**, only at the sizes it shows: `MARKS`, `PLACES`, `CLIPS`, `UNDOS` or `IDLES` in
   `export_all.py`, or its list in the `export_*.py` for the kit, the crest, the pictures or the backdrops. A mark's
   name is its collection's: *Shield: welcome (open door)* is `welcome-open-door`. A clip is also listed in `marks.blend`'s
   `render_clips.py`. A new starter joins `render_all_marks.py`'s list too, and needs a budget in
   `audit_build.py`.
5. **Close Blender and export**: `blender -b --factory-startup --python-exit-code 1 --python export_all.py`. Never two
   Blenders at once, as renders can come out wrong with no error. `-- --no-render` only remakes the masks from the last
   renders, so a change to the art doesn't show.
6. **See it in the window**: add it to `masks()` in `art/mock/build_mock.py`, draw it with `ink(...)` and build the mock
   ([how](../mock/README.md)).
7. **Check it** in every look and a custom one, in *Korcari*, at 100, 150 and 200%, with motion off, and squinted at.
8. **Put a sheet in the PR**: the masks, tinted, at their real sizes, in every look. Record the pass in ART-PASSES.md.

## Files
A mask is `<piece>@<size>.png` and `@<size>@2x.png`, the size in device-independent pixels, with `-arrive`, `-idle` or
`-undo` after it for a clip, and `-bare` in the piece's name for *Korcari*'s. It's grey with alpha: alpha is the shape;
grey is the light, where 50% leaves the look's colour as it is. `export/` and `renders/` are never committed; the app
keeps its own copies, at only the sizes it draws, so once it draws a piece, a PR that changes it brings the new masks.
