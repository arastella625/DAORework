# Ornament starters

Starting shapes for the medieval touch, to shape however you like. Nothing here is in the app yet.
[ADR-0052](../../docs/adr/0052-our-own-art.md) says why these sources live in the repository and how they're exported;
`renders/`, `export/` and backups stay out of it.

| File | What it is | Save the renders with |
|---|---|---|
| `clasp.blend` | Iron corner bracket over mitred oak, with three rose-head rivets (the corner one big) | `render_corners.py` (all four corners) |
| `band.blend` | Tooled-leather strip (made for behind the header; ADR-0058 gives that place to the looks' backdrops, so it waits for another), one repeating tile, worn along the middle, hand-stitched with one mend | `render_band.py` |
| `marks.blend` | Three bodies, each saying one thing: the Shield (the headline marks), the Roundel (the Mods tiles) and the Banner (the crest of a mod with no picture). The Shield has the Pass 1 tick and ! switched off, and also has an archway (*Welcome*) and an arrow (*One thing first*), and Pass 1's options beside them. The picks are the open door, the signpost, the nail !, the lantern and the bare candle (see ART-PASSES.md); the lantern is the one switched on. The Roundel carries the lantern and the nail ! (Pass 10); the Banner carries the crest charges, key, hammer and wheel (Pass 13); their old tick and ! are switched off | `render_all_marks.py` (every mark and the plain shield, three times each: full, `-small` and `-bare`; the plain one has no bare) |
| `rig.blend` | The light every piece shares: *Light: top left* (clasp, marks), *Light: from above (band)*, and the world *Soft ambient*. The pieces link it, so change the light here | nothing to render |
| `materials.blend` | The surfaces one maker would share (ADR-0056): *Smith's iron* and *Hewn oak: adze scoops* (node groups) and the *Rose head nail* mesh. marks.blend and clasp.blend link them, so change them here | nothing to render |
| `atmosphere.blend` | Pass 22's studies in air, for the bigger set pieces (never behind a mark): four scenes, *Light through a window* (two shafts with dust drifting in them), *Mist at a forest's edge*, *Embers rising* (over a burning keep's wall) and *Wisps in the Fade* (floating islands). Pick a scene at the top of the window to see it. Also each look's backdrop for behind the header (Pass 26, ADR-0058): three scenes a look, *Backdrop: <look> (far)*, *(air)* and *(near)*, each one tile of a band that repeats sideways | `render_atmosphere.py` (each study's still; add `-- loops` for every frame of its 4-second loop) and `render_backdrops.py` (every backdrop layer; `export_all.py` runs it) |
| `frames.blend` | Pass 29's window kit, its frames: gilt rules for a card, one for a panel, along the header's lower edge, and a divider with a knot of two rings; the smith's iron for a sheet and along the change banner. Each is its own collection, and each edge repeats (*Repeats along the edge*), so the window repeats it without a seam. `rig_frames.py` builds them afresh. Below them, Pass 30's controls, each once in gilt and once in iron (`rig_controls.py`, with `rig_frames.py`'s helpers; run that first). Below those, Pass 31's six page emblems and fifteen icons in gilt wire (`rig_emblems.py`, the same helpers) | `render_frames.py` (each piece alone, into `renders/frames/`; `export_frames.py` cuts the masks) |
| `export_all.py` | Renders every piece, then writes the shading masks the app tints to `export/` (`<piece>@<size>.png` and `@<size>@2x.png`, size in device-independent pixels) | `blender -b --factory-startup --python-exit-code 1 --python export_all.py` |

To run one: open the Scripting tab, pick the script in the text editor's list, then Run Script. Renders land in
`renders/` next to each file. F12 is fine for a quick look, but it only shows the render, it doesn't save it. These
notes are also inside every file as the text `READ ME`.

To render and export everything at once, close Blender and run `export_all.py` from a terminal (the line in the table).

## What the pieces are for
A medieval touch, not a new art style. The window should still feel calm (0.8.0 is the "makes sense" release), and
the words and buttons stay the main thing. An ornament earns its place if it makes the window feel like a well-kept
book or a smith's work, and nobody has to look at it to use the app.

## Rules that keep the art usable
- **Stay grey.** The app paints each theme's colour over the shape (gold in Witch of the Wilds, bronze in Blood and
  Shadow, lavender in The Fade, none in Korcari). Colour in the material is thrown away, but light and shadow are kept.
- **Keep the background transparent.** The shape's outline becomes the mask.
- **Keep the light where it is**, top left (from above for the band). Every piece in the window must agree on where
  the light comes from, or they look pasted on. The suns are linked from `rig.blend`, so a piece can't drift on its
  own; to change the light, change it there.
- **Take the shared surfaces from `materials.blend`** (ADR-0056). A piece's iron is a thin material: the linked
  *Smith's iron* group with this piece's values (*Time and use*, *Polish* and *Shine on the edges*, *Rub brightness*,
  *Lightness*, *Roughness*). Its hammer dents and fine grain are in each part's own space; *Dents follow the
  Coordinates* at 1 puts both in the coordinates the piece feeds it, for a piece that repeats (the window kit's).
  Change the values in the piece; change the recipe in `materials.blend`. Never make a linked group local: that's a
  copy, and copies drift. `export_all.py` stops if a piece can't find what it links.
- **Check it small.** The clasp shows at about 34 px, a mark at about 24 to 46 px, the band at 80 px tall. Detail
  under about 1/40 of the piece disappears. Bold shapes and a clear silhouette read best.
- **Nothing from Dragon Age.** No griffons, Grey Warden heraldry, Chantry sunburst or anything traced from the games
  (LEGAL_BOUNDARIES.md). Our own shapes, or classic medieval motifs nobody owns.
- **Red stays for danger only.** Shapes are grey anyway, but don't plan a piece around being red.

## Built properly (the build check every pass ends with)
Each drawing has a triangle budget for where it shows, and `audit_build.py` checks it (`export_all.py` runs it first
and stops if a drawing is over):

| Drawing | Shows at | Budget |
|---|---|---|
| Clasp | 34 px | 4,000 |
| Band | 80 px tall | 12,000 |
| Shield, big / small | up to 128 / 46 px | 12,000 / 4,000 |
| Roundel (the Mods tiles) | 32 px | 4,000 |
| Banner, big / small | up to 160 / 40 px | 12,000 / 4,000 |
| Each piece of the window kit: a frame, an edge, the divider, a control | up to 26 px tall (the switch's groove), corners of 8 to 24 px | 4,000 |

- **Nothing thinner than a pixel at the largest size** it's exported at; it becomes surface or goes. Strokes that
  only read together as a texture (a darned grid, a frayed hem, a crack) may stay, and say so in the object property
  *Build: why*.
- **Curves** at resolution 6 or less; thin strokes with a bevel resolution of 1. **Turned parts** (*Screw*) turned
  only as many times as their size needs.
- **Options not picked** are left out of the view layer (unticked in the Outliner), not just hidden, so they're
  never evaluated or rendered. Tick one back in to use it.
- **Lighter versions are modifiers named *Build: …*** (un-subdivide, decimate), so the editable shape stays as it was.
  `build_properly.py` makes them, and running it again changes nothing.
- **Renders** use the GPU when there is one, 4 light bounces, and keep the scene between a clip's frames.

## How the files are built (so the edits stay easy)
- Each plate is a flat **outline** with two modifiers: *Thickness* (Solidify) and *Rounded edges* (Bevel). Reshape it
  by moving the outline's points in Edit Mode, and the depth and edges follow. Each plate's *rim* is its own object;
  if you change the outline a lot, delete the rim and inset a new one (Edit Mode, I).
- Ticks, the !, lines and the band's motif are **curves**. Move their points, or set *Bevel > Depth* for a thicker
  stroke.
- Rivets and studs are squashed spheres. Duplicate them (Shift D) for more.
- In marks.blend the Shield has two bodies: *big (planks)* and *small (plain)*. Tick an object's custom property
  `Fine detail` (Object Properties > Custom Properties) to keep it out of the small render.
  Each mark is also rendered *bare* (no body) for Korcari; an object with `Hole when bare` is left out of that render.
  Only a body collection named *big* or *small* is rendered. The Roundel has only *small*; its other fields (*other*,
  *old*) wait there; the Banner has *big (linen)* and *small (plain)*, and its folds are the shape key *Folds (push
  me)*. To swap one in, first rename the current *small* to *other*, then rename the one you want to
  *small*; the render stops with a message if two share a size.
- The Banner can move: *Banner wind (lattice, Wind 0 = still)* has a property *Wind*. Leave it at 0 for every still
  render (the motion is then switched off in the render); set it to 1 and press Play to see the 4-second loop, the
  crest's breeze (Pass 24). Its *Cloth* property picks the motion: 1 the baked cloth (Pass 21), 0 the old sway.
- The headline marks, the tiles' marks and the crests have *-arrive* clips (Pass 23): each has a control empty
  *Clip: … (<Property> 0 = the still)* keyed from frame -36 to 0. Leave the scene at frame 0 or later for stills.
- The lantern's and the candle's flames also have *-idle* loops (Pass 24), keyed on the same controls from frame 200
  to 296: scrub there to watch them. Every property is 0 at frames 0, 200 and 296, so the stills and clips don't change.
- The motion is made by re-runnable texts in the Scripting tab, each undoing what it made and making it again:
  *rig_idle.py* (the flames' loops; it runs *rig_weight.py*, the clips keyed from the physics in *weight.py*, which
  runs *rig_clips.py* first) and *rig_banner_cloth.py* (the Banner's cloth; it runs *rig_banner_motion.py* first). To
  change how something moves, change its numbers in *weight.py* and run the rig. The cloth takes about 10 seconds to
  bake. *IDLE_STRENGTH* in *weight.py* sets how strongly every loop moves (0.5 halves them all, for the minute test).
- **atmosphere.blend is made by a script**, *build_atmosphere.py* (it runs *atmo_kit.py* first): running it again
  makes every scene fresh, so change a study's numbers there rather than by hand, or a re-run loses the change. The
  windows are live cuts (*Boolean* modifiers): move or reshape a *cutter* and the window follows.
  - The air is a box with a volume material: a little even haze (what makes far things lighter and softer) and,
    where there's more (mist, smoke, wisps), noise shaped into it. The dust and the embers are points on a mesh drawn
    as tiny spheres by the *Drift (Pass 22)* geometry nodes.
  - Everything moves on a 48-frame loop driven by the frame itself: the noise drifts round a circle through its own
    fourth dimension, and each ember rises once a loop. Frame 48 is frame 0 again, so the loop has no seam, and its
    first frame is the still (ADR-0057 section 5).
- **The backdrops** (Pass 26) are made by *build_backdrops.py* (it runs *backdrop_kit.py*, which runs *atmo_kit.py*):
  run it again after changing a look's numbers there. Each layer is its own scene, so nothing is switched on or off
  between renders. A layer's things are drawn once, from x = 0 to 128 m, in a collection that's in no scene (*Witch:
  far firs (one tile)* and so on), and empties hang that collection a tile to either side: edit the one tile and the
  band follows. The air's noise goes round a circle once a tile (*periodic_noise*), so it repeats too. The camera
  looks straight on (orthographic) and renders 256 px past the tile's right edge; the export checks that overlap is
  the tile's start again, then cuts it off. The embers also repeat a band above and below, so the app can let them
  rise.
- The Banner hangs by *rig_banner_drape.py* (the gather and pleats are numbers at its top); run *rig_banner_cloth.py*
  after it, so the wind moves the hanging cloth. The Roundel's characters are made by *rig_roundel.py*: change
  *PICK* there to use another (rope rim, lobed flange, wolf's teeth or hand-forged).
- Your crest's parts kit (Pass 28) is *Crest kit (Pass 28)*, made by *rig_crest.py*: the heater and banner are linked
  copies of the plain bodies (the banner's cloth its own copy), moved past every starter; the round shield, the kite and
  the oak leaf are made there. Each part is marked *field*, *rim* or *charge*; the stitched charges for the banner
  (*stitched_charges.py*) are marked *wool* or *cord*, each charge's pieces a list of outlines there, laid flat over the
  kit's banner. *sew_into_cloth.py* settles the kit's cloth again with each charge sewn on, into its shape key *Hanging
  (charge)* (change *STIFF* there for how much a charge bends with the folds), and lays the charge a little wider so it
  hangs its size. *render_crest.py* renders the kit alone, at four times the scene's size (*SUPER*; the export brings it
  down) with a soft fill from the eye that lights the kit alone (*FILL*: higher, the folds go flat; lower, their shade
  goes near black once tinted), and hangs each charge with its cloth only while it renders (kept hanging, its cut meshes
  made the file 4 MB larger), so in the file the charges lie flat above the folds and the cloth shows its first hanging.
  Anything left inside a starter's frame shows in every one of its marks, so keep the kit where it is. *export_crest.py*
  tones each part against its own plain render, and the banner's fields and sewn charges against the plain banner's
  field.
- Pass 27's pictures for empty places are a fifth starter, *Places*, made by *rig_places.py* (it runs
  *rig_moments.py* first). Places has no body: each mark is a whole small scene, fitted into the frame by the empty
  named *Places: <mark> (the scene)*. The bookcase, the keys and locks, the ledger and the compass on its map are made
  by *build_places.py*, one function each (`bookcase()`, `keys_and_locks()`, `ledger()`, `compass()`), from numbers at
  the top of each. The export shades them against the plain shield. Keep commas out of a mark's name: the render's
  file name keeps them.
- Pass 32's pictures for the other pages are a sixth starter, *Pictures*, at x 11, made by *rig_pictures.py* with
  *rig_places.py*'s helpers (its part above `def build():`). Like Places it has no body; one function draws each
  scene (`scroll()`, `rail()`, `crossed()`), fitted by the empty *Pictures: <mark> (the picture)*. Keep curves coarse
  (cord a pixel or two wide needs 3 steps a span, no bevel steps): the audit holds Pictures to 4,000 triangles.
- Pass 33's familiar, the ferret, is a seventh starter, *Familiars*, at x 13.2, made by *rig_familiars.py* with
  *rig_places.py*'s helpers. Its poses are numbers in the text *familiar_poses.py* (*REST*, *SPEAKING*, *POINTING*,
  *ASLEEP*), each made by `pose()`; change one and run *rig_familiars.py* again. Its body and tail are tubes along (x,
  y, z, thickness) points; its head, legs and paws are eggs. Keep every pose the same shape of mesh: the clips are shape
  keys (*rig_familiar_clips.py*), each key the ferret in another pose, so a part added to one pose must be added to all.
  Between two keys a vertex moves in a straight line, so a body that turns between them shrinks and slides. Lying down
  is drawn afresh on every frame it shows (*LYING_DOWN*, from the tracks in *CURL*, one per part, each with its own
  timing), so its body bends in an arc: to change the motion, move a track's keys, not the poses. A turn between two
  keys of a short clip stays under about 75 degrees. Its character is mostly in its head: `look` turns it toward you,
  `roll` cocks it, and a sleeping head reads best rolled onto its side. A curl that turns away from you reads as a
  straight line from the camera's height, with the head hidden behind it: curl toward you, tip it toward you (`tilt`)
  and let it wind in (`spiral`). To flip a pose left to right on screen, mirror it in depth (negate z, heading, bend,
  tail, look and roll) then turn it 120 degrees round: add 120 to its heading and look, and turn its hips' place with
  them (the camera looks 30 degrees round). Its fur is a texture on *Generated* coordinates; others would slide as a
  clip's keys move it. Tinted in hard light, any grey under about 0.29 falls below 3:1 on every look's card, so a dark
  surface at its outline (a sable's tail and legs) or the side the light leaves in shadow sinks into the card (33c).
  So its legs, feet and tail are their own material at 0.4, the second on *Its mask, legs and tail*: `ferret_meshes`
  puts every face of that mesh not made by `head` on it. The mask and nose stay at 0.16, so its face keeps its mask.
- Every linked library is a sibling, `//materials.blend` or `//rig.blend`. Link from the file's own folder; a link
  made from another worktree keeps that worktree's path.
- Pass 25's moments are made by *rig_moments.py*, the motion in *moments.py* (plain Python, like *weight.py*). The Hall's
  lantern is one collection, *Hall lantern (one, drawn three times)*, left out of the view layer and hung by empties:
  edit it and every lantern follows. An empty's *Unlit* (0 lit, 1 dark) is what its glass reads. Its wall is
  *wall_mesh()* in *build_hall.py*: the seed there gives another hand-laid wall.
- The band's motif and studs repeat with an *Array* modifier: edit the first tile on the left and the other eight
  follow. The leather grain repeats exactly every 4 units, so the render tiles with no seam. Keep the frame 4 wide.

## Ideas to try
**Clasp**
- A trefoil or fleur end in place of the spear tip (add points to the outline's two tips).
- Scroll the corner (a curl where the arms meet), or cut a small opening through the corner plate.
- Fewer rivets read better small; one big corner rivet may be enough.

**Band**
- Swap the lozenges for a vine or knotwork motif, which suits Witch of the Wilds; draw it as a curve in the first tile.
- Make it quieter: shallower grain (the *Bump* strength in the leather material), or the motif only near *Play*.
- Try it as a narrow strip (a belt) under the tabs instead of behind the whole header.

**Readiness marks** (instead of the seal)
- *Shield*: a heater shield with a tick, which reads "protected, all good".
- *Roundel*: an iron boss, the quietest of the three.
- *Banner*: a hanging pennant, which could sway a little if it ever moves.
- Not built yet, and worth a sketch: a lantern or candle that is lit when ready and dim when something needs a look;
  a key; a quill's tick on a scrap of parchment.
- Whichever wins, it needs both states to read apart at 24 px by shape alone (the colour helps, but can't be the
  only difference).
