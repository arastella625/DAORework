# Passes over the starters

The starters are blockouts: they have the right shapes, but nothing says what they are made of or what they mean.
These passes take them from "grey shapes" to "things somebody made". Each pass makes one kind of change to every
piece and ends with a render sheet. You pick what stays before the next pass starts, so a later pass never builds on
a choice you haven't made.

They go from big to small, the way a painter works: what it *says*, then what it's *built* from, then its *surface*,
then its *age*, then *who made it* and *what it's been through*, then whether it *fits the window*. Changing the silhouette after the wear is painted means painting
the wear again.

## Pass 0: What each piece is made of
One line per piece, decided before any texture. The theme paints its own colour over everything, so two materials
can only look different through **light, roughness and pattern**, never through hue. Iron next to wood reads because
iron is smooth with sharp highlights and wood is matte with grain.

| Piece | Made of (suggestion) |
|---|---|
| Clasp | Black iron strap over aged oak (done in your clasp.blend) |
| Band | Tooled leather, stitched edges (done) |
| Shield | Oak planks with an iron rim; the mark is iron nailed on |
| Roundel | One hammered iron boss with a flange and rivets |
| Banner | Heavy linen on a crossbar; the mark is stitched in |

One shared `materials.blend` (iron, oak, leather, linen) that every file links from, so a change to "iron" changes it
everywhere and the pieces always look like a set.

## Pass 1: Say it at 24 px (meaning and silhouette)
The archway is the warning: an arch on its own is an upside-down U. A mark has to say its word by shape alone, at the
smallest size, before anyone has learned what it means.

| Headline | Today | Suggested shape | Why it reads |
|---|---|---|---|
| Welcome | Archway | **A door standing open**, one leaf swung out, the opening lit from inside | Open door = come in; the bright opening does the talking |
| One thing first | Arrow | **A signpost with one arm** | One arm, one way to go; an arrow says "next", not "first" |
| Not ready yet | ! | **The ! as a hammered nail**, or a broken chain link | The ! is universal; the nail just makes it belong |
| Ready to play | Tick | **A chiselled tick**, or a lit lantern | The tick already works; the lantern is a warmer option |
| Ready, without your mods | Plain | **The shield with an empty hook** or a bare strap | Plain looks unfinished; "nothing hung here" is deliberate |

The test sheet: all five side by side at 24, 34 and 46 px, grey and in each theme's colour. If two can't be told
apart squinting at 24 px, change a shape, not the shading.

**Picked (2026-11-16)**, from `renders/pass1-sheet.png`. These go on to Pass 2:

| Headline | Pick | Collection in marks.blend | Still to solve |
|---|---|---|---|
| Welcome | Double doors thrown open, lit from inside | *Shield: welcome (open door)* | |
| One thing first | Signpost: the post on the middle, one arrow-shaped board | *Shield: one thing first (signpost)* | |
| Not ready yet | Nail ! | *Shield: needs a look (nail)* | |
| Ready to play | Lantern, lit | *Shield: ready (lantern)* | The chiselled tick is the runner-up if the lantern ever feels too busy |
| Ready, without your mods | A bare candle, lit (picked over the empty hook) | *Shield: without your mods (candle)* | |

Together they share one idea: **light means good**. The three ready or welcome states (door, lantern, candle) glow;
the two that ask something of you (nail, signpost) don't. The older marks (archway, arrow, !, tick, chiselled tick,
empty hook) stay in the file, switched off, in case you want them back.

**Centred (2026-11-16)**, sheet in `renders/centre-sheet.png`. A mark sits on the shield's middle by its *whole* shape,
not by its first part. A symmetric mark centres itself, so the door became double doors and the signpost's post moved
onto the middle line, carrying one arrow-shaped board with a swallowtail behind. A shape that can't be symmetric (the
hook) is moved until its outline is centred, even though its plate then sits left of the middle. Heraldry places
charges this way. A double hook was tried and dropped: at small sizes it reads as an anchor.

## Pass 2: How it's built (secondary forms)
- **Shield**: three vertical planks with grooves, a gentle curve across (real heater shields bow), the iron rim held by
  nails, a horizontal strap or a small boss behind the mark.
- **Roundel**: a raised ring, a flange with six rivets, a slight dome.
- **Banner**: real folds (a cloth sim, or a few shape keys you can push around), a crossbar with turned ends, a short
  fringe.
- **Marks** become their own material sitting *on* the body: an iron tick nailed to wood, a stitched tick on linen.
  The edge where two materials meet is what makes a thing look made.

**Done on the Shield (2026-11-16)**, sheet in `renders/pass2-sheet.png` (Pass 1 left, Pass 2 right):
- Three planks (*Shield plank left/middle/right*), each turned 4° on its inner edge so the shield bows. Turn a plank's
  Y rotation for more or less bow; the strap pieces and their nails are its children and follow.
- An iron edging band (*Shield edging*) bent where the planks meet, with *Edging nail* studs every 0.21.
- A strap across the top, one piece per plank and a nail into each.
- On the marks: a keystone and two hinge straps on the door; a longer signpost arm with a bigger point, a pointed post
  and two nails; a rose head on the nail and a washer under its dot; a crossbar, lip and knob on the lantern; a second
  plate nail and a ball end on the hook.
- The Pass 1 body and rim are in *Shield blockout (off)*, switched off. The Roundel and Banner aren't touched.

**What the sheet shows:** big, the shield now looks made. At 24 to 34 px the plank grooves and the strap compete with
the marks, and worst with the ones that are tall and thin (the nail ! and the hook), because they run the same way as
the grooves. That's the job Pass 3's two detail levels are for: the small render keeps the edging and the mark and
drops the grooves, strap and nails.

## Pass 3: Surface (textures)
Procedural node textures, value only, from the shared materials: oak grain (your clasp's *Aged wood grey*), hammered
iron (Voronoi dents in the bump), a coarse linen weave, the leather grain you already have.

The catch is scale: detail smaller than about 1/40 of the piece turns to mush at 24 px. So each file gets a
**Fine detail** collection (grain, weave, nail heads, scratches) that renders for the big uses (the headline card at
96 to 128 px, *About this mod*) and is switched off for the small render. Icon designers do the same, drawing the 16 px
icon separately instead of shrinking the big one.

**Done on the Shield (2026-11-16)**, sheet in `renders/pass3-sheet.png` (Pass 2, then Pass 3 big, then Pass 3 small):
- Four new materials, each with its knobs labelled in the node editor:
  - **Oak grey**: the planks, door leaves and signpost. Each board takes its own piece of the grain, and an object's
    `grain_angle` property turns the grain (the signpost arm has 90°, written as 1.5708).
  - **Hammered iron grey**: the edging, strap, nails and every iron part of the marks.
  - **Stone grey**: the door frame, keystone and signpost ground. An object with `stone_courses` set to 1 gets joints:
    wedge stones round the arch, courses below.
  - **Wax grey**: the candle, darker than its flame so the flame still reads.
- **Two detail levels.** *Shield body: big (planks)* holds the planks, edging, strap and nails. *Shield body: small
  (plain)* holds the Pass 1 body and rim, now in oak and iron, hidden in the viewport. Objects with the custom property
  `Fine detail` (hinge straps, rings, the signpost's nails, the rose head and washer, the lantern's lip and knob, the
  candle's wick) are left out of the small render. These are a body and a property instead of one *Fine detail*
  collection, because the fine parts belong to different marks.
- `render_all_marks.py` renders each Shield mark twice: `mark-shield-<mark>.png` big and `mark-shield-<mark>-small.png`
  small. The Roundel and Banner have no detail levels, so they render once as before.

**What the sheet shows:** small, every mark is a clean shape again, which is the point of the small level. Big, the
grain reads as wood, though it's still more wavy than real oak; a straighter grain is a one-number change (the
*Distortion* on the *Grain lines* node).

## Pass 4: Age (wear and story)
- Edges polished bright where hands would hold them (an edge mask from the Bevel node or Pointiness).
- Grime darkening the grooves and around rivets (ambient occlusion).
- One honest flaw each: a nick in the shield rim, a darned patch on the banner, one rivet replaced with a newer one.
- Keep it gentle: 0.8.0 is the calm release, so a well-kept heirloom, not a battlefield wreck.

**Done on the Shield (2026-11-16)**, sheet in `renders/pass4-sheet.png` (Pass 3, then Pass 4 big and small) and a
close look in `renders/pass4-closeup.png`. Every node this pass added has "(Pass 4)" in its label.
- **Hammered iron grey**: edges polished lighter and shinier, grime darkening the corners, and faint darker patches
  (old heat and oil). The knobs: *Edge width*, *Polish on the edges*, *Grime reach*, *Grime darkness*, *Patch depth*.
- **Oak grey** and **Stone grey**: rubbed, paler edges and darker corners, laid over their Pass 3 colour.
- Honest flaws, all tagged `Fine detail`:
  - a **nick in the edging** on the right side. It's cut by the wireframe cube *Nick in the edging (cutter, move me)*;
    move or turn the cube and the nick follows.
  - one **replaced nail** on the left, *Edging nail 05 (the new one)*: rounder, shinier, not yet dented.
  - the **signpost board has sagged** 1.5° on its nails (the arm's Z rotation).
  - a **second, shorter drip** on the candle.
- The Roundel and Banner are still untouched, so the banner's darned patch waits for them.

**What it shows:** the wear is on purpose quiet. It's clear up close, a faint warmth at the sheet's size, and gone at
24 px, which is right for the calm release. If you want more age, raise *Grime darkness* first; it reads at smaller
sizes than edge polish does.

## Pass 5: Made by hand (the medieval part)
What makes a thing look medieval isn't age, it's that **a person made it with hand tools**. Nothing is machine-straight,
nothing repeats exactly, and the smith and the carpenter left their marks. Pass 2 built the right parts; this pass makes
them look forged and hewn.
- **Nothing quite straight.** Planks of slightly different widths with gently wavering edges; the strap a touch out of
  level; nails spaced by eye, each a little different in size and turned a little.
- **Forged iron, not cast.** Every round nail becomes a four-faceted rose head. The strap ends in a smith's flourish (a
  spear point or a split curl) instead of a square cut, and the door's hinge straps end in scrolls. The edging thickens
  and thins where it was hammered round the shield.
- **Hewn wood, not sawn.** Shallow adze scoops across the planks (long Voronoi cells in the bump) and slightly rounded,
  hand-planed board edges.
- **Dressed stone.** Chisel marks across each stone of the door's arch, and the arrises (edges) softened unevenly.
- **The marks too.** The signpost's point is cut with a few straight knife facets, not one clean line; the lantern's
  frame is riveted at the corners; the candle is hand-dipped, a little thicker at the bottom.

**Done on the Shield (2026-11-16)**, sheet in `renders/pass5-sheet.png` (Pass 4, then Pass 5 big and small) and close
looks in `renders/pass5-closeup-door.png` and `renders/pass5-closeup-signpost.png`.
- **Boards:** the two joints moved (0.02 and 0.012), so no two planks are the same width, and each joint wavers a
  little, as if planed by hand.
- **Strap:** a touch out of level (it climbs 0.018 per unit to the right), joined where the planks now meet, with spear
  ends from the smith.
- **Edging:** its thickness and inner edge wander, as if hammered round the shield.
- **Nails:** every round nail is now a four-faceted rose head, each a little different in size and turn. They share one
  mesh, *Rose head nail*, so reshaping it reshapes them all. *Edging nail 05 (the new one)* stays round on purpose: a
  later smith's nail.
- **Door:** the hinge straps end in scrolls.
- **Tool marks:** adze scoops in *Oak grey* (*Adze scoops*, *Adze depth*) and chisel strokes in *Stone grey*
  (*Chisel strokes*, *Chisel depth*). Their nodes are labelled "(Pass 5)".
- **Marks:** the signpost's point is cut with a few knife strokes and its edges aren't quite straight; the candle is
  hand-dipped, thicker at the bottom; the lantern's frame has a rivet at each corner (*Fine detail*).
- Each object this pass reshaped has the property `Made by hand`, so running the pass again never doubles the change.

**What it shows:** up close it now looks forged and hewn; the spear-ended strap and scrolled hinges do the most. At
the sheet's size the uneven strap and rose heads still read; at 24 px nothing changed, as planned.

**Tweaked (2026-11-16):** the marks no longer share the shield's oak. The door leaves and the signpost are now
*Walnut grey (the marks)*: darker, finer and straighter grain, planed smooth (barely any adze) and oiled (a little
shine). It started as a copy of the oak, so its knobs have the same names. Sheet: `renders/mark-wood-sheet.png`.

## Pass 6: Related, not repeated (cohesion between the shield and its marks)
Reusing a surface ties things together, but reusing too much makes the mark melt into the shield, as the shared oak
did. Heraldry has solved this for 800 years: the **field** (the shield) and the **charge** (the mark on it) must
contrast, while one hand and one style make them a set. So this pass asks, for every surface: *should these two read
as the same thing, or as two things that belong together?*

- **Same thing, so share it:** anything one craftsman would have made for both. The smith made all the iron, so every
  nail, strap and scroll keeps the same rose heads, hammer dents and polish, on the shield and on the marks.
- **Belong together, so vary it:** surfaces that sit on top of each other. The field gets the rough, broad, lighter
  version (hewn oak, the edging's dull iron); the charge gets the finer, darker or smoother one (walnut, blackened or
  oiled iron, dressed stone). Same family, different member.
- **One echo per mark.** Each mark borrows *one* shape from the shield so they rhyme without copying: the signpost's
  point echoes the strap's spear ends; the lantern's bail could curl like the door's hinge scrolls; the nail !'s rose
  head is the shield's own nail, made big. One echo is cohesion, three is a copy.
- **Keep proportions in step.** Stroke widths, bevel sizes and nail sizes come from one small scale (say three sizes of
  nail, two strap widths), so the marks look drawn by the same hand as the shield.
- **The iron on the marks**: blacken it (darker, a little oily shine) so the lantern, nail ! and hook read as objects
  placed on the shield, not as part of its edging.
- **Two tests at the end.** *Squint*: at sheet size, every mark separates from its shield at first glance. *Swap*: put
  any mark on another body (the Roundel, the Banner) and it still belongs, which proves the cohesion comes from the
  style, not from the one shield.

**Done on the Shield (2026-11-16)**, sheet in `renders/pass6-sheet.png` (before, then Pass 6 big and small), close
looks in `renders/pass6-closeup-lantern.png`, `-candle.png` and `-nail.png`, and the swap test in
`renders/pass6-swap-test.png`.
- **Blackened iron grey (the marks):** every iron part of the five marks (lantern, nail !, candle dish and foot, the
  door's hinge straps and rings) is now darker with a little oily shine. It's a copy of *Hammered iron grey*, so the
  knobs are the same: *Polish on the edges* holds its value, *Shine on the edges* its roughness.
- **Shared, on purpose:** the smith's nails. The signpost's nails and the lantern's rivets keep the shield's hammered
  iron and the shared *Rose head nail* shape.
- **One echo per mark:**
  - the lantern's ring became a bail whose feet curl like the door's hinge scrolls;
  - the nail !'s head *is* the shield's rose-head nail, made big;
  - the candle's foot ends in two small scrolls;
  - the signpost's point already echoes the strap's spear ends, and the door is where the scrolls come from.
- **Proportions in step:** two nail sizes (small 0.026 for the edging and the lantern, medium 0.036 for the strap and
  the signpost), each nail still a little different; one thin stroke (0.014) for hinge straps, the lantern's bars and
  lip, and the washer.
- **Tests:** *squint*: every mark now separates from the shield at first glance, and at 24 px the nail ! and the
  lantern read better than before. *Swap*: all five marks belong on the Roundel and the Banner too. The door is the
  tightest fit on the Banner, where its light on the ground is cut short.

## Pass 7: Time and use (worn and old)
Pass 4 made a well-kept heirloom. This pass gives it a past: what years of use, weather and keeping would really do.
- **Weathered oak.** The soft wood between the grain wears away, so the grain stands up in ridges (much stronger grain
  relief), the wood silvers paler, and checks (thin cracks along the grain) open near the plank ends. One plank has a
  split at its bottom end, held by an extra nail.
- **Rust that runs.** Each nail leaves a faint darker streak running down the wood below it, and the iron gets pitted
  where it was rusted and scrubbed. (Value only: the streaks are darker, never orange.)
- **Old paint, mostly gone.** Shields were painted. A faded division (say, per pale, or a chevron) survives in patches,
  worn through to the wood at the edges and where hands held it. The theme reads it as a second tone, and it's the first
  sketch of *your crest*.
- **Where it was used.** The bottom point is scuffed and darker, because shields rest on the ground point first. The
  strap is rubbed bright in the middle where it was gripped.
- **The marks.** The door's threshold is worn into a dip in the middle; the signpost's board has weathered paler than its
  post; the candle has melted into a small puddle in its dish; the lantern's glass has one cracked pane.

Passes 5 and 7 go on the **big** level only, all tagged `Fine detail` where they're objects. The small level stays the
clean shape it is, so the window stays calm at 24 px and the age shows where there's room for it: the headline card and
*About this mod*. Turn any of it down if a piece starts to look like a battlefield wreck instead of something kept.

**Done on the Shield (2026-11-16)**, sheet in `renders/pass7-sheet.png` (before, then Pass 7 big and small) and close
looks in `renders/pass7-closeup-open-door.png`, `-signpost.png`, `-lantern.png` and `-candle.png`. Every node this pass
added has "(Pass 7)" in its label.
- **Weathered oak**, only where an object's `Time and use` is 1 (the three big planks; the small body has none, so it
  stays clean): the grain stands up in ridges, the wood silvers paler, and checks open near the plank ends.
- **Old paint:** a chevron, worn through in patches and gone from the edges (*Paint strength*, *Chevron width*,
  *How much paint is left*). It's the loudest new thing at the sheet's size, where it reads as a pale diagonal. Kept at
  full strength (your call, 2026-11-16); *Paint strength* is the knob if that ever changes.
- **The point** is scuffed darker, where the shield rests on the ground.
- **Iron:** pitted where it rusted (*Pits*, *Pit depth*), and the strap is rubbed bright in the middle.
- **Rust that runs:** ten faint dark streaks below the strap, its nails and four top edging nails. They're thin planes
  just above the wood using *Rust streak grey* (dark, fading as they run down); move or stretch one to move a streak.
- **A split** in the left plank's bottom end, cut by *Split in the plank (cutter, move me)*, with *Nail across the
  split* holding it.
- **The marks:** the signpost's board (with `weathered` 1) has gone paler than its post with its grain standing up;
  the door's threshold is worn into a polished dip; the candle has a wax puddle in its dish; one lantern pane is
  cracked.
- All new objects are `Fine detail`, so the small level is unchanged.

## Pass 8: One light, one export
- A *Light rig* collection kept in one file and linked into every other one, so all the pieces agree on where the light
  comes from (top left; from above for the band).
- One export script that renders every piece and both detail levels, and turns them into the shading masks the app
  tints (the step the mock already uses).

**Done (2026-11-16):**
- **`rig.blend`** holds the light: *Light: top left* (linked by clasp.blend and marks.blend), *Light: from above
  (band)* (linked by band.blend) and the world *Soft ambient* (linked by all three). Each piece's own sun and world are
  gone, and its camera collection is now *Camera (keep as is)*. Before and after renders match to within render noise
  (largest pixel difference 2 to 11 levels out of 255 on single pixels, average effectively 0).
- **`export_all.py`** opens each piece, runs its own render script, then writes 70 masks to `export/`: the four clasp
  corners at 34 and 68, the band at 80 and 160 tall, and the five picks plus the plain shield at 24, 34, 46, 48, 68 and
  92 (from the small level) and 96, 128, 192 and 256 (from the big one). The marks it exports are listed at the top of
  the script.
- Check sheet: `renders/pass8-export-check.png`, the masks tinted gold and lavender the app's way at real sizes.
- Backups from before the link, on the owner's machine only (`.gitignore` keeps `*.before-*.blend` out of the
  repository): `clasp.before-rig.blend`, `band.before-rig.blend`, `marks.before-rig.blend`.

## Pass 9: In the window
Put each pass's renders into the clickable mock in all four themes, and check the ornaments are still quieter than the
words. If anyone looks at an ornament before the headline, it's too loud.

**Done (2026-11-16)**: the clickable 0.8 mock (a private page, not in the repository) now uses
the exported masks: the clasps, the band, and the five picks as the Home card's headline marks. Checked in all four
looks.
- Witch of the Wilds, Blood and Shadow and The Fade: every mark reads at 64 px and stays quieter than the headline
  words; the blackened iron carries each mark against its tinted shield.
- **Korcari broke, and is fixed.** Korcari draws ornaments flat (no shading), and a mark inside a shield is only
  shading, so every headline showed the same blank shield. Now each mark is also rendered **bare**: no body, no fine
  detail, and lit openings left out so they read as holes (objects with the property `Hole when bare`: the doorway's
  light, its light on the ground, the lantern's glass). `export_all.py` crops each bare mark to its own shape and writes
  `mark-shield-<mark>-bare@<pixels>.png`; the mock gives Korcari those. In Korcari the marks are now five flat emblems:
  a doorway, a signpost, a !, a lantern with its panes, a lit candle.
- The rows' small status marks in the mock are still the old Roundel; the passes didn't cover them.
- `export_all.py` takes `-- --no-render` to remake the masks from the renders already there.

**Changed in review (2026-11-17)**, from the reviews of the pull request that adds these files:
- A bare mark was cut out of the shield-sized render, only about 90 to 125 px across, and blown up to 256 px. Now the
  render script closes the camera in on each bare mark, so it fills the 256 px frame like the shield does, and the
  cropping in `export_all.py` is gone.
- Each mask was shaded against its own picture's middle brightness, so the same oak came out a little lighter or
  darker from mark to mark and from the small drawing to the big one. Now every mark is shaded against the plain
  shield (the small marks against the small plain shield), the clasps against one corner, the band against itself.
- The masks are named by where they show: `<piece>@<size>.png` and `<piece>@<size>@2x.png`, size in
  device-independent pixels. A mark shown below 48 uses the small drawing at 1x and 2x, from 48 up the big one, so
  moving the window to a sharper screen never swaps the drawing. The old names were pixel sizes, and 48 px was both
  the small drawing's 24 at 2x and the big drawing's 48 at 1x.
- The command now has `--python-exit-code 1`, so a failed export ends with an error.

## Pass 10: The small marks (the Roundel on the Mods tiles)
The Mods tab's three tiles (*Add-ins*, *Override mods*, *Runs in the game*) each show *Ready* or *Needs a look* with a
mark at 32 px. They're still the Pass 0 Roundel with its tick and !, the last old pieces in the window.

- **Same word, same picture.** *Ready* is the lit lantern and *Needs a look* is the nail !, the same marks as the Home
  card's headlines. Someone who learned them on Home reads the tiles without learning anything new.
- **The Roundel catches up with Passes 2 to 7 in one go**, because the Shield already made the choices: a raised ring, a
  flange with the smith's rose-head rivets, a slight dome, hammer dents, and one knock on the rim.
- **Field and charge must contrast, so pick one of two fields** (rendered side by side):
  - *A. All iron*: a pale, polished boss under the blackened marks. Quietest, but iron on iron may not separate.
  - *B. A small targe*: a round oak disc in an iron rim, the Shield's family made round, which ties the tiles to Home.
- **Only the small and bare drawings.** Tiles show at 32 px, below 48, so the Roundel never needs the big drawing.
  Korcari gets the bare marks flat, as on Home.
- **Tests**: at 24 and 32 px the two read apart by shape alone. *Squint* picks the field. *Swap*: the two marks moved
  from the Shield to the Roundel still belong. `export_all.py` gains the Roundel at 32 (and 64 at 2x).

**Done (2026-11-22)**, picked **A, polished iron**. Sheet in `renders/pass10-sheet.png` (rows: A lantern, A !,
B lantern, B !, in gold and lavender, at 64, 32 and 24 px, then Korcari's flat marks), close-up of both fields in
`renders/pass10-fields-close.png`.
- **The boss** (*Roundel boss (iron)*) is a profile line turned by a *Screw* modifier: a slight dome, a raised ring and
  a flange. Move the line's points in Edit Mode and the whole boss follows. Its material, *Polished iron grey (the
  roundel)*, is the smith's hammered iron made lighter and smoother.
- Six of the shield's rose-head nails go round the flange, and *Knock in the rim (cutter, move me)* dents the ring
  at the lower right.
- The Roundel is now 1.8 across (it was 1.6), the Shield's height, so both fill the frame alike.
- **The marks are linked copies** of the Shield's lantern and nail !: reshape one on the Shield and the Roundel's copy
  follows. Each hangs from an empty (*Lantern on the roundel (move, scale me)*, *Nail on the roundel (move, scale
  me)*), at 1.3 times the Shield's size and centred by its whole shape.
- The targe (B) is kept in *Roundel body: other (oak targe)*, and the Pass 0 disc in *Roundel body: old (blockout)*.
  The render script only draws a body named *small* or *big*, so renaming swaps a field in. The old tick and ! are
  switched off.
- Tests: *Squint* passes at 24 and 32 px for both fields; A is the calmer next to text, B's grain turns to stripes
  behind the mark. *Swap*: the Shield's marks sit on the Roundel unchanged.
- `export_all.py` writes `mark-roundel-ready-lantern` and `mark-roundel-needs-a-look-nail` at 32 (and `@32@2x`), with
  their `-bare` versions; the mock's Mods tiles use them.

## Pass 11: The clasp and band join the set
The clasp and the band were made before Passes 3 to 7, so they share the light (Pass 8) but not the hand. Next to the
finished marks they can look like they came from another shop.

- **The smith's iron is shared** (Pass 6): the clasp's rivets become the same rose heads, and its strap gets the
  shield's hammered iron with its dents and polish.
- **Wood that touches the shield's wood varies**: the clasp's oak moves to the Shield's hewn oak family, keeping its own
  grain angle.
- **Time and use** (Pass 7) where hands would touch: the band's leather is darker and smoother near the middle, its
  stitching a little uneven, and one stitch is mended.
- **One echo each, at most**: the clasp's spear tip already echoes the shield's straps, so the band borrows nothing.
- **Still quieter than the words.** The test is the mock in all four looks: the clasps and band must look made by the
  same hands as the marks, and still recede behind the headline.

**Done (2026-11-22)**, sheet in `renders/pass11-sheet.png` (before on top, after below, in gold and lavender: the band
at 160 and 80 px tall, the clasp at 68 and 34).
- **The clasp's iron is the smith's.** Its rim uses *Hammered iron grey (the smith's, from marks.blend)*, a copy of the
  shield's iron with the grip rub turned off (nobody grips a clasp). Its three rivets are now the shield's rose heads
  (*Rose head nail (from marks.blend)*): a big one on the corner, which carries the clasp at 34 px, and a smaller one
  on each arm. The old ball rivets wait in *Clasp: old rivets (off)*.
- **Your mitred oak keeps its grain** and gains the shield's adze scoops (Pass 5), laid along each board's own grain.
  The nodes are labelled *(Pass 11)*; *Adze depth* sets how deep.
- **The band's leather** is darker and smoother along the middle, a little patchy, and its grain is rubbed flat there
  (*Worn along the middle (how wide)*, *Darker where worn*, *Smoother where worn*). The first try was twice as dark
  and read as smudges between the lozenges, so it was halved. The wear depends only on the distance across the strip
  and on the leather's own 4-unit circle, so the band still tiles: its two edges differ no more than neighbouring
  columns, as before.
- **The stitches** are a little uneven (*A little uneven (Pass 11)*, a Displace after the Array), and one is mended
  with a cross-stitch in newer, lighter thread (*Mended stitch (move me)*). The mend repeats once per tile; at 80 px it
  is a detail you find, not one you see.
- These copies of the smith's iron and nails don't follow changes made in marks.blend. A shared `materials.blend`
  (Pass 0's suggestion) would make them one; it isn't built yet.
- Backups, on the owner's machine only (`.gitignore` keeps `*.before-*.blend` out of the repository):
  `clasp.before-pass11.blend`, `band.before-pass11.blend`.

## Pass 12: One maker's materials
Passes 10 and 11 copied the smith's iron and rose heads into clasp.blend, so a change in marks.blend no longer reaches
the clasp. Pass 0 suggested the fix: one file of shared materials that every piece links, the way they link the light
from `rig.blend`.

- **`materials.blend`** holds the shared recipes as node groups with inputs
  ([ADR-0056](../../docs/adr/0056-one-makers-materials.md)): *Smith's iron* (the hammered, blackened and polished
  irons are one recipe with different values), *Hewn oak* (the grain, fibres and adze scoops every oak shares),
  *Tooled leather*, *Linen* for the Banner, and the rose-head nail.
- **Each piece links them** and keeps thin materials of its own: the group plus this piece's values, and around it
  whatever only this piece has (the shield's old paint, the clasp's cracks and mitre seam). A surface only one piece
  uses, like the walnut, the stone or the wax, stays where it is.
- **Proof it changed nothing**: every render before and after matches to within render noise, as Pass 8 proved for
  the light.
- ADR-0052 §2 names only the light as shared, so ADR-0056 comes first.

**Done (2026-11-22).** `materials.blend` holds two node groups and one mesh, and marks.blend and clasp.blend link them
by relative path, as they link the light:
- **Smith's iron** is the shield's *Hammered iron grey* rebuilt node for node, with inputs for every value the irons
  differ in. Each iron is now a thin material: the piece's coordinates, the group, and its values.

  | Material | Values |
  |---|---|
  | *Hammered iron grey* (marks.blend) | all at their defaults |
  | *Blackened iron grey (the marks)* | *Time and use* 0 (no pits, rust or rub), *Polish on the edges* 0.34, *Shine on the edges* 0.3 |
  | *Polished iron grey (the roundel)* | *Lightness* 0.55, *Roughness* 0.55 |
  | *Hammered iron grey (the clasp)* (was *… (the smith's, from marks.blend)*) | *Rub brightness* 0, coordinates from the clasp |

- **Hewn oak: adze scoops** is the Pass 5 scoops, the part both oaks really share. The shield's *Oak grey* and the
  clasp's *Aged wood grey* each call it with their own grain directions and depth (1.1 and 0.35); the rest of each oak
  stays its own.
- **Rose head nail** is the one nail mesh. Every nail and rivet keeps its material on the object, so the shield's
  hammered nails, the blackened rose head on the nail ! and the clasp's rivets are still each their own iron.
- **Nothing changed in a picture**: all 58 renders and 172 masks were made before and after. The largest render
  difference is 4 levels out of 255 on one pixel (mean about 0.0005); the masks, which stretch light and shade, differ
  by at most 6 levels on 2 pixels. Pass 8 accepted 2 to 11 levels on single pixels for the light.
- `export_all.py` now stops if a piece can't find what it links, naming it, instead of rendering pink into the masks.
- The band's leather stays in band.blend until the Banner is its second user (ADR-0056 rule 2).
- Backups, on the owner's machine only: `marks.before-pass12.blend`, `clasp.before-pass12.blend`.

## Pass 13: Say it by kind (crests for a mod with no picture)
ADR-0050 §3: a mod with no picture shows a crest in the theme's colours, by its kind. It shows in a Mods row (about
40 px), on a card, and on the mod's *About this mod* page (about 160 px), so it needs the small and big drawings.

- **The body is the Banner**, the third starter, so a crest never looks like a status: the Shield says how the game
  is, the Roundel says how a kind of mod is, the Banner says what a mod *is*.
- **One charge per kind**, picked like Pass 1 from a sheet at 24, 40 and 64 px. Suggestions to start from:

  | Kind | Suggested charge | Why it reads |
  |---|---|---|
  | Add-in | **A key**, or a scroll with a ribbon | It opens something new in the game |
  | Override mod | **A hammer**, or a patch stitched over cloth | It reworks what's already there |
  | Runs in the game | **A lit brazier**, or a gear-like wheel | It runs while you play (but *light means good* belongs to the headlines, so it may stay unlit) |

- **The tests**: the three read apart by shape alone at 24 px; none can be mistaken for a headline mark or a tile
  mark; and *Swap*: on the Shield they'd still look like the set.

**Picked (2026-11-22)**: **key** for an add-in, **hammer** for an override mod, **wheel** for a mod that runs in the
game. Sheet in `renders/pass13-sheet.png` (each at 64, 40 and 24 px in gold, 40 and 24 in lavender, then all six at
24 px beside the headline and tile marks), close-up in `renders/pass13-close.png` (key, hammer, brazier; scroll,
patch, wheel).
- The six are flat outlines in *Banner: add-in (key)*, *(scroll)*, *Banner: override (hammer)*, *(patch)*, *Banner:
  runs in the game (brazier)*, *(wheel)*, in the marks' blackened iron for now (Pass 14 stitches them in). Each part is
  its own piece: two shapes in one piece that overlap cut a hole, which is what first put a slot down the key's shaft.
- **What read**: the hammer is a bold T at every size. The key is a keyhole shape at 24 px with its ring on top, so it
  stays apart from the headline !, whose dot is at the bottom. The wheel is clear from 40 px and a spoked disc at 24.
- **What didn't**: the scroll and the patch both melt into a rectangle at 24 px, and the brazier reads as a stool.
- **Not mistaken for a status**: in the squint strip the Banner's swallowtail keeps every crest apart from the
  Shield's and the Roundel's marks. The wheel stays unlit, so light still means good only on the headlines.
- The mock's vector crest drew *runs in the game* as a lit lantern, the *Ready* mark; it now draws the wheel. The
  mock's crests stay vector shields with their field divided by the mod's name until Pass 14 gives the Banner its
  drawings.
- The old tick and ! on the Banner are switched off. Backup, on the owner's machine only: `marks.before-pass13.blend`.

## Pass 14: The Banner catches up
Passes 2 to 7 for the Banner in one go, as Pass 10 did for the Roundel, now on the shared materials.

- **Built**: real folds (a few shape keys you can push around), a crossbar with turned ends, cords.
- **Surface**: linen with a visible weave on the big drawing, plain on the small; the charge stitched in, not nailed.
- **Age**: a darned patch (waiting since Pass 4), frayed hem threads, the cloth a little sun-faded at the folds.
- **Made by hand**: uneven stitching round the charge, like the band's.

**Done (2026-11-25)**, built toward Pass 17's row for the Banner (linen, the charge appliquéd and edged in couched
cord, a sleeve over a crossbar with turned finials). Sheet in `renders/pass14-sheet.png` (the three crests tinted
gold and lavender at 160, 96 and 40 px, 40 at 2x, then Korcari's flat marks), close-up in `renders/pass14-close.png`
(big drawing above, small below).
- **Two drawings, like the Shield**: *Banner body: big (linen)* and *Banner body: small (plain)*; the Pass 0 shape
  waits in *Banner body: old (blockout)*.
- **The cloth** is a grid that follows the old outline exactly. Its folds are a shape key, *Folds (push me)*: slide it
  for deeper or flatter folds, or sculpt it. They are flat on a panel under the charge (appliqué stiffens the cloth)
  and round the darn, so the charge always sits on a flat field and reads at 40 px.
- **The sleeve** wraps a walnut crossbar with turned finials, with a tassel hanging at each end (big drawing only).
- **The charges are appliquéd**: dark wool (*Wool grey (the banner's charge)*) sewn on the linen, each piece a hair
  above the last so overlaps don't flicker, edged in couched cord held down by small, uneven stitches. The cord and
  stitches are `Fine detail`, so the small and bare drawings show just the wool shape.
- **Age and hand**: a darned patch in newer linen on the left tail, frayed threads along both tails' edges, and the
  linen a little lighter where the folds stand out (sun-faded). The linen has a plain weave with slubs, seen up close.
- The new materials (*Linen grey (the banner)*, its newer darn, wool, cord, thread) stay in marks.blend: only the
  Banner uses them (ADR-0056 rule 2). The crossbar is the marks' walnut.
- `export_all.py` exports the three picks and the plain Banner at 40 px (small) and 96 and 160 px (big), with bare
  versions: 214 masks in all. The Shield's, Roundel's, clasp's and band's masks are unchanged.
- The motion rig (Pass 16) was made on the blockout. The new cloth, bar and charges don't carry its *Wind:*
  modifiers yet.
- Backup, on the owner's machine only: `marks.before-pass14.blend`.

## Pass 15: In the window, all together
Pass 9 again, with everything: the headline marks, the tile marks, the clasps, the band and the crests in the mock, in
all four looks, at real sizes. The test is unchanged: nobody looks at an ornament before the words, and every piece
looks made by the same hands.

**Done (2026-11-25)**: the clickable mock (a private page, not in the repository) now uses all 214 masks from Passes 9
to 14, checked live in all four looks at real sizes.
- **Every piece is ours now**: the headline marks on Home, the Roundel marks on the Mods tiles, the clasps and the
  band, and the Banner crests for mods with no picture, in the Mods rows (40 px), on cards and on a mod's *About* page.
- **A crest keeps the mock's idea**: its field is divided by the mod's name (plain, per pale, per fess, per bend,
  quarterly, a chevron), so no two picture-less mods look alike, and the Banner's light and shade and its dark wool
  charge lie over the field in hard light. The field's two tones are the look's metal and its accent mixed with metal:
  Blood and Shadow's accent text is the same colour as its metal, so a division made from it vanished there.
- **Korcari** shows each crest's charge alone, flat, in the heading colour: a key, a hammer, a wheel.
- **The test passes**: on Home, *Ready to play* and its sentence come first and the shield, band and clasps stay
  behind them. On the Mods tab the crests sit among the mods' own pictures without outshouting them, and every piece
  shows the same iron, wood, light and hand.
- Found on the way, in the mock only: the *Could break quests* warnings drew their icon at full width, because the
  icon had no size; it's 15 px now, like the others.

## Pass 16: Motion (things that move when something happens)
A test is already in marks.blend: the Banner sways from its bar while folds run down the cloth (*Banner wind (lattice,
Wind 0 = still)*). One property, *Wind*, drives it all: at 0 the motion modifiers are switched off in the render, so
every still is the same pixels as before (checked against Pass 13); at 1 it plays a 4-second loop whose last frame
flows into its first. Preview: the private *Banner motion test* page.
Since Pass 14 the rig sits on the real Banner: the cloth, its darning and the charges sway and ripple, the tassels
only sway, and the crossbar, sleeve and finials hold still (the lattice's top row is on the bar). Every ripple starts
from one point at the bar (*Banner wind source (the bar)*), so pieces with different origins ripple in step.

- **Motion says something changed, then rests.** The door swings open on your first visit; the lantern's wick
  catches when the game becomes ready; the nail ! is struck in once when something needs a look; the signpost's board
  swings and settles; a crest's banner lifts once when you turn its mod on. Each plays once, in about a second.
- **Loops only for what is alive by nature**, and slow: a flame's flicker, a banner in a breeze while you point at it.
  Never more than one loop on screen at a time, and nothing in a long list loops.
- **Stills always exist.** Windows' *Animation effects* off, the window in the background, or Korcari: every piece shows
  its still.
- **Drawn the same way as the stills**: Blender renders the frames, `export_all.py` turns them into one strip of grey
  masks per piece and size, and the app tints them exactly as it tints a still. A glow that only brightens can be the
  app fading one still over another instead.
- The app side (when each piece plays, the setting, the strips' budget) is drafted as
  [ADR-0057](../../docs/adr/0057-motion.md) (Proposed), and needs a place on the roadmap before any App code.

## Realism passes (Passes 17 to 22): the medieval look, made believable
Passes 2 to 7 made the pieces look made. These make them look *real*: things a smith, a joiner or a chandler of the
time would recognise. The guide is how such things were actually made, which also keeps them our own: real history,
not anybody's game.

Two rules hold for every one of them:
- **Realism lives in the big drawing and the motion.** The small drawing stays plain (ADR-0052 §4), and every pass
  ends with the 24 px check: if a mark reads worse, the detail goes.
- **Still grey, still calm.** Realism comes from shape, roughness, relief and light, never from colour, and never
  louder than the words.

## Pass 17: Made the way it was made (period construction)
Each piece rebuilt to how it would really have been made. Suggestions:

| Piece | How it was really made |
|---|---|
| Shield | Glued oak boards faced with linen or rawhide under gesso, the edge bound in rawhide or iron, nails clenched (bent over) on the back |
| Lantern | A *lanthorn*: panes of thin horn, not glass, so the light comes through soft and milky; a pierced tin or iron top for the smoke |
| Candle | On a pricket (an iron spike) rather than in a socket; the wax uneven where it was dipped |
| Door | Planks on ledges, strap hinges ending in curls, studded with clench nails, under a rounded arch |
| Key | A warded key: a bit cut to pass the wards, a hollow shank, a bow forged round and a little out of true |
| Hammer | A smith's cross-peen, the face crowned and polished by use, the handle wedged through the eye |
| Banner | Wool or linen, the charge appliquéd and edged in couched cord, a sleeve over a crossbar with turned finials, cords and tassels |

**Done (2026-11-25)**, before and after in `renders/pass17-close.png` (lantern, candle, door, key, hammer; before on
top), the small sizes in `renders/pass17-strip.png` (64, 24, 32 and 40 px tinted, before on top).
- **The lanthorn**: its panes are horn now (*Horn panes, lit (the lanthorn)*): milky, mottled in layers, and softer
  than glass, still the lightest thing on the lantern. Its cap is pierced; the piercings let a little light out. The
  Roundel's lantern shares the panes.
- **The candle** is dipped: faint rings where each layer of wax set, seen close up.
- **The door**: each leaf is three planks with dark seams (*Walnut grey, planked (the door)*), studded with two rows of
  clench nails (the shared rose-head nail, blackened).
- **The key** has a warded bit (slots cut to pass the wards) and a bow a little out of true; **the hammer** a crowned
  face, and its eye and wedge picked out in cord. Their couched cords and stitches follow on the same objects.
- **Not changed, on purpose**: the shield stays oak boards bound in iron, one of the ways they were really made; a
  linen-and-gesso facing would hide the planks picked in Passes 3 to 7, so it waits as your option. The candle's
  pricket and the key's hollow shank can't be seen from the front. The Banner was already made this way in Pass 14.
- **The 24 px check passes**: every new shape is `Fine detail`, and the small marks look as before.
- Backup, on the owner's machine only: `marks.before-pass17.blend`.

## Pass 18: Close up (surfaces at the scale they really have)
- **Oak** shows its rays: the silver flecks of quarter-sawn oak, and open pores along the grain.
- **Hand-forged iron** has fire scale (a dark skin, flaking at edges), hammer facets, and a bright polish only where
  it's handled.
- **Linen** has a weave with slubs (thicker threads at random), **leather** its pores and creases, **wax** a soft
  sheen and drips that thin as they run.
- **Roughness from measured ranges**, not guesses: polished iron smooth, fire scale and linen matte, wax in between.

**Done (2026-11-25)**, before and after in `renders/pass18-close.png` (plain shield, lantern, clasp, Roundel, candle;
before on top) and the oak alone in `renders/pass18-oak.png`; the small sizes in `renders/pass18-strip.png`.
- **The smith's iron is hand-forged** (in *Smith's iron*, so every iron follows): a dark, matte skin of fire scale
  that has flaked off in places and is worn away on the edges, and hammer facets, small flat planes over the dents.
  A new input, *Fire scale*, sets how much is left: 1 on the shield, the marks and the clasp, 0.15 on the Roundel's
  polished boss.
- **The oak shows its rays and pores**: silver flecks running across the grain, a little lighter and smoother, and
  short dark pores along it. Both oaks share them through a new group in materials.blend, *Hewn oak: rays and pores*
  (ADR-0056: one maker's surface), each with its own grain directions. The first strength barely showed at 256 px,
  so the flecks were made larger and lighter.
- **The band's leather** has pores and creases running along the strip, laid on the circle its grain already uses,
  so it still tiles: its edges differ by 0.0037, against 0.0048 between neighbouring columns.
- **Wax** has a soft sheen and a little light through it (roughness 0.45, some subsurface).
- **Roughness from measured ranges**:

  | Surface | Roughness |
  |---|---|
  | Polished iron (the Roundel's boss, worn edges) | 0.25 to 0.35 |
  | Fire scale | about 0.78 |
  | Oak | 0.85, the rays about 0.7 |
  | Linen | 0.88 |
  | Wax | 0.45 |

- **The 24 px check passes**: the new surfaces are finer than a pixel at small sizes and average out; the small marks
  look as before.
- Backups, on the owner's machine only: `materials.before-pass18.blend`, `marks.before-pass18.blend`,
  `clasp.before-pass18.blend`, `band.before-pass18.blend`.

## Pass 19: Light that behaves (contact, bounce, glow)
- **Contact shadows** where every charge meets its field and every nail meets its wood, so nothing looks pasted on.
- **The lit pieces light their surroundings**: the lantern and candle cast a warm pool on the shield around them, and
  the doorway's light spills out onto its sill.
- **A little bounce** from the field into the undersides of the charge, so dark iron still shows its shape.
- Still one sun from `rig.blend`; this adds what real light does around it, not a second light.

**Done (2026-11-25)**, before and after in `renders/pass19-close.png` (lantern, candle, door, nail; before on top),
where it changed in `renders/pass19-diff.png` (grey is no change, lighter is lit, darker is shadowed), the small sizes
in `renders/pass19-strip.png`.
- **Contact shadows**: the colour darkens where something sits right over it (an ambient-occlusion reach of about 0.02
  to 0.025), in *Smith's iron* (so every iron), the shield's oak and the Banner's linen. Every strap, nail and mark now
  has a thin dark line where it meets its field, which the sun's shadow alone didn't give.
- **The lit pieces light what's around them**: a soft point light where each one's light comes from, the light the
  object gives off rather than a second sun. *Light pool: the lanthorn* leaves a halo on the shield, *the candle
  flame* a glow round the flame, *the doorway, on its sill* a band of light on the sill. They are `Fine detail`, so
  the small drawings stay plain. The first strength lit only the lantern and candle themselves; set higher and
  stronger, they reach the shield.
- **Bounce** was already there: Cycles carries light through four diffuse bounces, so the dark iron's undersides
  already catch light from the field. Nothing to add.
- **The 24 px check passes.**
- Backups, on the owner's machine only: `materials.before-pass19.blend`, `marks.before-pass19.blend`.

## Pass 20: Lived in (history you can read)
- **Soot** above the lantern's chimney and the candle's flame, faint on the shield behind them.
- **Wax** dripped on the candle's dish and once, long ago, on the shield.
- **Wood that moved**: a board slightly cupped, a hairline gap where two boards shrank apart.
- **Nothing quite symmetric**: rivets of a few sizes, a hinge strap a touch longer on one side, a key bow out of round.
- **Repairs** that tell a story: a newer board, a replaced nail (Pass 7 has one), a patched banner (Pass 14).

**Done (2026-11-25)**, before and after in `renders/pass20-close.png` (candle, lantern, door; before on top), the
soot and wax up close in `renders/pass20-zoom.png` (before, after for the candle, then the lantern), where it changed
in `renders/pass20-diff.png` (grey is no change, lighter and darker are what changed), the small sizes in
`renders/pass20-strip.png`.
- **Soot** (*Soot above the lanthorn*, *Soot above the candle*): a sheet laid on the middle board, narrow at the
  flame and wider as it rises, dark at the flame and fading upward. How dark is the object's *Soot* property (0.85
  and 0.9). The first strength was there in numbers but lost among the shadows under the strap, so it was made
  denser and wider.
- **Wax**: a run over the candle dish's lip, coming out of the puddle, and one old drop on the shield below the dish
  that set as it ran, duller and dustier than the candle (*Wax grey, old*).
- **Wood that moved**: the old left board, the one with the split, is cupped, its edges a little higher than its
  middle, so the light falls off across it (in the oak's surface, read from the board's *Cupped* property; the
  boards are flat outlines, so a real bend would need new geometry). It has also shrunk away from the middle board: a
  shape key, *Shrank apart*, moves its inner edge in, not at all where the strap holds it and 6 mm at the bottom.
- **Seen through the gaps**: the gaps between the boards were see-through to the app's background (alpha as low as
  0.03), so on a light theme they would have shown light. A back now sits behind the boards (*Shield back (seen
  through the gaps)*), and the gaps show shadowed oak on any theme.
- **A repair**: the right board is a newer one (*Time and use* 0.35, so less silvered and worn, and the old paint
  stops at it), held by a new strap nail (*New iron grey*). Its two rust streaks are hidden, since it hasn't rusted
  yet; turn them back on in the outliner if you want them.
- **Nothing quite symmetric**: the right door's lower hinge strap was set 5 mm lower than the left one's. Rivets of
  a few sizes (Pass 7) and the key's out-of-round bow (Pass 17) were already there, and so were the replaced nail
  (Pass 7) and the patched banner (Pass 14).
- **The 24 px check passes**: the new pieces are `Fine detail`, and the small marks and the Banner are unchanged.

## Pass 21: Motion with weight (real physics)
Each clip in ADR-0057 moves the way the real thing would.
- **The lantern swings like a pendulum of its size** (a longer hang swings slower), and its glow and shadow swing with
  it.
- **A flame flickers in two layers**: a quick small flutter over a slow lean, never a regular blink.
- **The banner is a cloth simulation** with wind, baked and blended into a seamless loop, so its folds fall and catch
  like real cloth (the test's lattice sway becomes its fallback).
- **The doors open with weight**: a slow start, a swing, and a small settle against the hinges.
- **The nail is struck once**: a sharp drop, a tiny bounce, a puff of dust that fades.
- **Secondary motion**: a key's ring, a banner's tassels and cords follow a beat behind.

**Done (2026-11-25)**. Before and after (before on top) in `renders/pass21-headline-a.png` (door, lantern) and
`renders/pass21-headline-b.png` (nail, signpost, candle), every other frame; the nail's dust up close in
`renders/pass21-dust.png`; the cloth's loop in `renders/pass21-cloth-loop.png`; a crest's gust and the Roundel's lantern
in `renders/pass21-crest-and-tile.png`.
- **Worked out, not placed**: each clip's curve now comes from a small simulation of the real thing, stepped 20 times
  a frame and keyed once a frame (*weight.py*, a text in marks.blend, so the numbers can be read and changed). Whatever
  still moves in the last few frames is eased to rest, so every clip ends exactly on its still.
- **The doors**: a push that builds over a quarter second (a slow start), the leaves swing, knock against the wall,
  bounce back about 7 degrees and settle, the hinges' sag bringing them home.
- **The nail**: let go, it falls under gravity, faster and faster; the board takes it like a stiff spring with a
  damper (a small squash and a tiny bounce); and a puff of dust is thrown out along the board, slowing in the air,
  spreading and thinning until it's gone by the still (*Dust puff*, *Fine detail*).
- **The lanthorn swings like a pendulum of its size**: nudged as it's lit, it swings on its knob (a 0.3 m lantern
  hanging 0.2 m below it swings about once a second) and the bail's rub stops it. Its glow and Pass 19's light pool
  swing with it, so its light and shadow move too. The Roundel's lantern does the same inside its holder.
- **The signpost's board** rocks on its top nail as a pendulum too, a little slower, being longer.
- **A flame flickers in two layers**: a quick small flutter (3 to 6 a second, under what 12 frames a second can show)
  over a slow lean, made of sines that never line up, so it never blinks regularly. The candle's flame also tips with
  the lean (*Lean*). Both calm before the still; the flames' loops are Pass 24.
- **The Banner is cloth**: Blender's cloth simulation of the linen hanging from its sleeve, under gravity, in a
  breath of wind from behind you on the left. The breath lifts it back from the bar (the left side first), the folds
  smooth and come back in new places, and it falls back to hanging still. Each run starts from the cloth hanging still
  and is eased back to it, so the loop's first frame is its still, as ADR-0057 asks, and every loop flows into the
  next. A crest's gust is the same, shorter and sharper.
- **How the cloth is kept**: the bake is stored as shape keys of a fine lattice (*Banner cloth (lattice, Pass 21)*,
  17 by 27 points, about 7 cm apart), one a rendered frame, so every piece stitched to the cloth rides with it, the
  curves of the charges as well as the meshes. The finest folds are as fine as the lattice; a denser one is two
  numbers in *rig_banner_cloth.py*. The old sway is the fallback: *Cloth* 0 on the wind lattice.
- **Secondary motion**: the tassels swing a beat behind the cloth, each a pendulum of its own length pushed by the
  same wind. The key and the other charges are couched onto the linen, so they move with it, not behind it; nothing
  hangs from them.
- **The stills didn't change**: across all 234 masks the stills differ from Pass 20's by at most 1 level in 255, the
  same as the band and clasp, which this pass doesn't touch (the GPU's noise). The ten clips changed, each still ends
  on its still, and every strip is within ADR-0057's budget.
- **One render came out wrong once**: on the first export the small Banner's crossbar ends rendered black in the
  still. The check that a clip ends on its still caught it, and the next export was right. It's the same kind of
  fault the *Built properly* pass saw; the check is what keeps it out of the app.
- marks.blend grows from 533 KB to 710 KB (the cloth's shape keys).

## Pass 22: Atmosphere (for the bigger set pieces)
Only where a whole scene is drawn (the look's backdrop, the setup hall, *Play*), never behind a mark.
- **Volumetric light**: a shaft of light with dust drifting through it, rendered as a grey mask like everything else.
- **Mist, embers and wisps** for the looks' backdrops (Witch of the Wilds, Blood and Shadow, The Fade), slow, seamless
  loops at the edge of the window.
- **Depth**: near things sharper, far things softer and lighter, as air does.

**Done (2026-11-26)**, four studies in a new file, `atmosphere.blend`, previewed on the private *Pass 22 Atmosphere*
page (each loop tinted in its look). The sheet of every still in every look is `renders/pass22-studies.png`. Nothing
in the app uses them, and `export_all.py` doesn't export them: Pass 26 decides how a backdrop is drawn.
- **The studies, one scene each**:
  - *Light through a window*, for the setup hall and *Play*: two shafts of sun through a lancet window and a small
    one, with dust drifting in the light (and unlit outside it, as it would be).
  - *Mist at a forest's edge*, for Witch of the Wilds: five rows of firs going back into the air, with mist lying low
    in banks. The low sun is behind the trees, so the mist glows.
  - *Embers rising*, for Blood and Shadow: a keep's broken wall and tower against the smoke of a fire behind it, with
    embers rising over the wall and nearer, each fading in and out.
  - *Wisps in the Fade*: islands of rock adrift, with thin curling wisps in patches at several depths.
- **Depth is the air itself**: every scene has a little even haze, so each row back is paler and softer, and the
  camera focuses near. The light falls from the top left, like the light on every mark.
- **Each moves on a 4-second loop** (48 frames at 12 a second) driven by the frame, so frame 48 is frame 0 again:
  the seam check differs by at most 0.08 in one pixel (the clip check allows 0.1), and the first frame is the still.
  The noise drifts round a circle through its fourth dimension; each ember rises once a loop.
- **A scene is shaded against a fixed middle** (a render brightness of 0.5), not against its own median like a mark:
  against its median, the keep's wall became the full tint and the fire's smoke blew out to white.
- **A backdrop can't move as a strip of frames.** Each loop as masks weighs 8 to 20 MB even at 1x (960 by 240),
  against ADR-0057's 400 KB at 2x, and ADR-0057 keeps loops for a flame or cloth. Pass 26 needs an ADR first. My
  suggestion: two or three still layers (far, near, the air) that the app drifts slowly against each other.
- **What the first tries got wrong**: the sun came in over the wall's top, so the hall got a ceiling and side walls;
  the first ruin read as tower blocks; the fire's light was 24 m square and reached in front of the wall; the wisps
  first averaged into an even haze, then ran to one vanishing point like warp lines, and are now thin lines in
  sheets. Rendering from a script, only the window's scene follows the frame, so at first only the mist moved:
  `render_atmosphere.py` now shows each scene before rendering it, and the seam check is what caught it.
- **Light to build**: 1,100 to 32,000 triangles a scene (the dust is most of the hall), 510 KB. On the owner's GPU
  the four stills take about 6 minutes at 1920 by 480, and each loop 6 to 9 minutes at 960 by 240.

## Making it move, and the bigger pictures (Passes 23 to 28)
Passes 16 to 22 set the rules and the realism. These make the motion and the bigger pictures for 1.0. They come after the realism passes, so the clips are rendered from the finished models, and
each still ends with the 24 px check.

## Pass 23: The clips (ADR-0057's motion, made)
- **Each headline mark gets its `-arrive` clip**, ending on its still: the doors swing open, the lantern's wick
  catches, the nail is struck in, the signpost's board swings and settles, the candle is lit. At most 1.5 seconds,
  12 frames a second.
- **The tile marks** play the same lantern and nail clips on the Roundel. **A crest** lifts once in a gust when its mod
  is turned on.
- **One property drives each clip**, like the Banner's *Wind*: *Open* on the doors, *Lit* on the wick and the candle,
  *Struck* on the nail. At its rest value the still is the same pixels as before, checked the way Pass 16 was.
- **`export_all.py` writes the strips** (`<piece>@<size>-arrive.png`, `@2x`), and checks that each clip's last frame
  matches the still and that every strip is within ADR-0057's budget.
- Sheet: every clip as a filmstrip at real size, in each look, and Korcari's still beside it.

**Done (2026-11-25)**, ten clips, previewed on the private *Pass 23 Clips* page; filmstrips in
`renders/pass23-filmstrips.png` (each clip's 19 frames left to right, the last its still).
- **The clips**: the doors swing open toward you and the doorway's light comes up (the light on the sill fades in
  from clear, not from black); the lantern's wick catches, flickers and settles; the nail is struck home; the
  signpost's board rocks on its top nail and settles; the candle's flame catches small and grows. The Mods tiles play
  the lantern and the nail on the Roundel, and each kind's crest lifts once in a gust (key, hammer, wheel, on the small
  Banner, where a crest shows in a Mods row). 1.5 seconds each, 19 frames at 12 a second.
- **One property per clip** on a control empty, *Clip: … (Shut / Unlit / Raised / Swing 0 = the still)*, and *Gust*
  on the Banner's lattice, keyed from frame -36 to 0 and holding 0 after, so every still and the Banner's loop
  (frames 0 to 95) are made exactly as before: all 70 renders of every mark at every level were compared pixel for
  pixel. The parts follow through pivot empties labelled *(Pass 23)* and through drivers on each glow's strength, so
  a glow's strength at rest stays the same number and Cycles samples it as before.
- **The nail, reworked after the owner's look** (it read like a zoom): only the nail moves, its dot and washer stay;
  it comes down faster and faster into the board with its shadow closing in, flattens a little on the blow, rebounds a
  touch and settles.
- **What the first try got wrong**: whole-number keys made Blender round every curve, so the doors jumped and the
  bounces vanished; the sill's light dimmed to a black slab; and the clip renderer moved the other bodies aside,
  which shifted the Shield-textured iron on the Roundel. Each clip's last frame is now checked against its still.
- `export_all.py` renders the clips (`render_clips.py`, inside marks.blend) and writes each as a strip,
  `<piece>@<size>-arrive.png` and `@2x`: the headline marks at 64, the tiles at 32, the crests at 40. It stops if a
  clip has more than 48 frames, doesn't end on its still, or has a 2x strip over 400 KB. Today's 2x strips are 19 to 133 KB.
- The rigs are re-runnable texts inside marks.blend, *rig_banner_motion.py* and *rig_clips.py*: each undoes what it
  made and makes it again, so they can be run on top of later passes. Pass 19's light pools go dark with their clips.
- **Still to come, from the owner's look**: the Banner looks fake and rigid, still and moving. Pass 21's cloth
  simulation and the *Built properly* pass are where that's fixed.
- Backup, on the owner's machine only: `marks.before-pass23.blend`.

## Built properly (between Passes 23 and 24)
The owner asked whether the models were built the way a professional would, or just put together; renders had
grown to over 20 minutes. An audit found both. The renders ran on the CPU with 12 light bounces and rebuilt the scene
for every clip frame, and several pieces drew far more than their largest size can show.

**Done (2026-11-25)**: every drawing now has a triangle budget for where it shows (`ART-NOTES.md`, *Built properly*),
`audit_build.py` checks it, and `export_all.py` runs the check first.

| Drawing | Before | After | Budget |
|---|---|---|---|
| Clasp | 3,948 (its old rivets, counted though unrendered) | 590 | 4,000 |
| Band | 13,564 | 5,614 | 12,000 |
| Shield, big / small | 8,734 / 1,218 | 8,718 / 1,218 | 12,000 / 4,000 |
| Roundel | 23,306 | 2,904 | 4,000 |
| Banner, big / small | 34,180 / 23,684 | 10,138 / 3,584 | 12,000 / 4,000 |

- **A full export (every still and the ten clips) took 1,370 seconds and now takes 109**, with the same 234 masks:
  the GPU when there is one (OptiX on the owner's RTX 4060), 4 light bounces, the scene kept between a clip's
  frames, unused options no longer rendered (39 stills instead of 76), and the lighter pieces.
- **The masks barely moved**: across all 107 still masks at 2x the median change is 0.0001 in grey and nothing in
  shape. The Roundel's tiles changed most (about 2% in grey: its ring is a little flatter and the knock is gone, which
  32 px can't show), then the big Banner's crests (about 0.5%: its folds a touch softer). These are the new baseline.
- **What changed, all named *Build: …* and re-runnable by `build_properly.py`**:
  - the Banner's folded cloth un-subdivided once, and the plain cloth decimated to 15%; both cloths' *Thickness* keeps
    only the top and the rim, since the back faces away from every camera;
  - the Roundel's boss turned 40 times instead of 128, its profile halved, its knock and the thickness the knock needed
    switched off;
  - circles of 48 points or more drawn with half the points (the wheel, its hub, the key's bow, their cords);
  - curves at resolution 6, thin strokes with a bevel resolution of 1; the crossbars, sleeves, finials and tassels
    turned only as often as their size needs;
  - the couching stitches, a third of a pixel even at 160 px, switched off; the darning, the frayed hem and the
    lantern's crack kept, because their strokes read together as a texture;
  - the band's studs and stitches decimated (repeated small parts);
  - options not picked (the old marks, the unpicked crest charges, the targe, the blockouts, the clasp's old rivets)
    left out of the view layer: the render script skips them and Blender doesn't evaluate them while you work.
- **Found on the way**: with a second Blender rendering on the same GPU, one export came out with the small Shield's
  iron rim black, and no error. Alone it rendered right every time. So `export_all.py` now won't start while another
  Blender is running (`-- --anyway` overrides it).
- **My own part of it**: Pass 23's Banner rig had subdivided the tassels four levels by mistake (a turned profile has
  no faces until its *Screw*), and its patch two levels more than it needed. Both are fixed in *rig_banner_motion.py*.
- Backups, on the owner's machine only: `marks.before-built-properly.blend`, `clasp.before-built-properly.blend`,
  `band.before-built-properly.blend`.

## Pass 24: What's alive (the idle loops)
- **The flames**: the lantern's and the candle's, a quick small flutter over a slow lean (Pass 21), never a blink.
- **The banner in a breeze**: the Pass 16 rig, slower and smaller, for a crest you point at on *About this mod*.
- Each loop is at least 3 seconds and seamless, and has its still.
- **The minute test**: watch Home for a minute. If the loop pulls your eye from the headline's words, halve it.

**Done (2026-11-28)**, previewed on the private *Pass 24 Idle Loops* page, which has Home's headline card for the minute
test (as made or halved, in each look) and every loop tinted the app's way.
- **The flames**: the lantern's and the candle's, 4 seconds each (48 frames at 12 a second), keyed on their Pass 23
  controls from frame 200 to 296, apart from the clips and the Banner's loop. Two layers, as in Pass 21: a quick small
  flutter (2.75 to 4.25 a second, under what 12 frames a second can show) on a slow lean (0.75 and 1.25 a second).
  Each layer turns a whole number of times in the loop, so its end flows into its start. The flicker is measured from
  the loop's first frame and squared, so it only ever dims, starts on the still's flame and comes back to it often, but
  never on a beat. The candle's flame also leans a few degrees either way with the slow layer, and dims a little as it
  leans. The lantern doesn't sway: only its light moves.
- **`export_all.py` writes them** as `<piece>@64-idle.png` and `@2x`: the lantern's 2x strip is 193 KB, the candle's
  247 KB. It stops if a loop is under 3 seconds or over 48 frames, doesn't start on exactly its still, jumps from its
  last frame to its first, or has a 2x strip over 400 KB. The Mods tiles have no loop: nothing loops in a grid.
- **The Banner in a breeze**: Pass 21's cloth loop (*Wind* 1), made slower and smaller: the breeze swells over 1.4
  seconds and dies away over 2, and the cloth reaches 0.40 m toward you where the old breath reached 0.67 m. It isn't
  exported yet. At *About this mod*'s size it is far over ADR-0057's budget (856 KB at 96 px, 2,085 KB at 160 px, both
  at 2x), and its first frame isn't yet exactly its still: turning *Wind* on switches on what lets the flat cloth bend,
  which shades it a touch differently before it moves. The owner decides: a bigger budget for this one loop, only at
  96 px, or the crest stays still.
- **The minute test** is one number, *IDLE_STRENGTH* in *weight.py*: 0.5 halves the flames and the breeze. It is 1
  until the owner has watched Home for a minute.
- **The stills didn't change**: all 39 renders and 228 of the 234 masks are within 1 level in 255 of Pass 22's, and
  so are the other clips' frames. The other 6 masks are the three crests' gust strips: running
  *rig_banner_cloth.py* again bakes the gust again, and the cloth doesn't bake exactly the same twice (on average 0.08
  levels in 255, a few edge pixels more).
- **Found on the way**: with no other Blender running, one export rendered the small Shield's iron rim black and
  another left the Roundel's nail head out of its still. The second was caught by the check that a clip ends on its
  still; the first nothing caught. The third run was right. It needs its own look (what goes wrong, and a check that
  catches it).
- *rig_idle.py*, a text in marks.blend, keys the loops: it runs *rig_weight.py* first, then adds the idle keys, so it
  can be run on top of later passes. *render_clips.py* renders the loops after the clips.
- Backup, on the owner's machine only: `marks.before-pass24.blend`.

## Character: the banner hangs, the Roundel is smithed (between Passes 24 and 25)
The owner's notes on 2026-12-01: "the flag does not look real at all and still looks stiff", and "the metal round
frames also have no personality to them yet".

**Done (2026-12-01)**, as the app draws them in `renders/character-sheet.png` (the Roundel tiles in their green and
amber at 64 and 32 px; crests in gold at 160 and 40). The private *Banner and Roundel* page plays the banner before and
after and shows the Roundel choices.
- **Why the banner read as fake**: its still was the hand-pushed *Folds (push me)* shape, and Pass 21's wind moved it
  through a cage of points about 7 cm apart, mostly toward you, which a front view hardly shows.
- **It hangs for real now** (*rig_banner_drape.py*): the linen is gathered onto its sleeve, pulled in by 12% with a soft
  pleat every 8 threads, and settles under its own weight in Blender's cloth simulation. The settled shape is each
  cloth's shape key *Hanging*, on at 1. *Folds (push me)* stays at 0 for a nudge by hand. Everything stitched onto
  the linen (the charges, the darned patch, the frayed hem) hangs with it through *Banner drape (lattice)*, about 4 cm
  between points, so the charges bend with the folds.
- **It moves like linen now** (three numbers in *rig_banner_cloth.py*):
  - the cloth's cage is twice as fine each way (33 by 53, about 3.6 cm);
  - the wind is 3,000 instead of 700;
  - the side wind blows mostly across the banner (about 100 degrees, not 135), so its edge and hem swing and the
    outline changes.

  The cloth starts from the drape, and every loop and gust still ends on its still.
- **The Roundel is smithed** (*rig_roundel.py*): four characters were offered (a rope rim, a lobed flange, wolf's teeth,
  hand-forged), and the owner asked for the lobed flange and hand-forged together:
  - eight lobes, no two the same size, as if cut by hand;
  - the whole a touch out of round, and hammer facets across the dome and the lobes;
  - mismatched rivets, one in each lobe, one of them newer;
  - a plate riveted over a crack at a lobe;
  - its own iron, *Smithed iron grey (the roundel)*: the smith's recipe with three times the fire scale (0.45) and a
    rougher face (0.72), so it reads worked by hand, not turned.

  It's *Roundel body: small (lobed, hand-forged)*. Today's turned boss (*other (iron, turned)*) and the other four
  characters stay in the file, left out of the view layer. The rig re-makes them all and keeps the pick.
- **Within budget**: the Roundel is 3,938 of its 4,000 triangles with the lantern on. The drape and the finer cage add
  no triangles. A full export (stills, clips and checks) took 166 seconds on the GPU, 238 masks, every clip ending on
  its still.
- **Pass 24's breeze, measured again** (it re-bakes with the new cloth; still not exported). Measured the same way
  on Pass 24's file and this one (the big Banner with the key, every other frame of the loop):
  - it moves more: about a third further toward you and twice as far to the side (the most any point of the linen
    moves from the still: 0.36 m toward you and 0.09 m sideways, where Pass 24's was 0.26 and 0.04). Pass 24's
    record gives 0.40 m measured on the cloth's cage, so on that scale it is now about 0.54 m, still under Pass 21's
    0.67;
  - its strips are a little smaller and still far over ADR-0057's 400 KB: 837 KB at 96 px and 2,024 KB at 160 px,
    both at 2x (Pass 24's: 858 and 2,083 the same way, matching its record's 856 and 2,085);
  - its first frame is closer to the still (the largest change 0.016, where Pass 24's was 0.035), but still not
    exactly it.

  The owner's choice from Pass 24 stands: a bigger budget for this one loop, only at 96 px, or the crest stays still.
  *IDLE_STRENGTH* still halves it.
- **The other stills didn't change**: compared with Pass 24's export, all 178 masks that aren't the Banner or the
  Roundel are within 1 level in 255 (the small Shield's iron rim among them). The Roundel's nail head is in its tile:
  where it sits, the nail tile differs from the lantern tile in 38 of 79 pixels (40 in Pass 24's).
- **Found on the way**: the first install of these scripts overwrote the newer *render_clips.py* with an old copy. It
  was caught by comparing every text before and after and put back, and installs now touch only the scripts they
  change. The Roundel rig's first version also brought the old marks back into the view layer; it now leaves anything
  that isn't its own alone.
- Backup, on the owner's machine only: `marks.before-character.blend`.

## Pass 25: Moments (the set pieces)
Three ideas for 1.0 made into short scenes from the pieces we already have (the same lantern, door, iron and wax), so
nothing new has to be learned. Each needs its own roadmap task, plays in at most 2 seconds, can be skipped, and has a
still.
- **The setup hall**: a row of unlit lanterns on a wall, one lighting as each first-run check passes (game found,
  documents found, backups ready).
- **Sealed**: while changes are applied the wax warms; when they're done a seal is stamped. *Undo* cracks it.
- **Play**: the Welcome doors open across the window, then the game starts.

**Done (2026-12-01)**, previewed on the private *Pass 25 Moments* page, which plays each moment in order with the
real strips, tinted. Two of the plan's ideas changed on the owner's word:
- *Sealed* is a **barred door**, not wax (the owner wasn't a fan of a wax seal): the Welcome doors and an oak bar.
- *Play* is on the **headline card**, not across the window: a window-wide strip would be many times ADR-0057's
  budget.

What's made, all from pieces already in the file (*rig_moments.py*, with the curves in *moments.py*):
- **The setup hall**: a stone wall with three wrought brackets and three lanterns, a new starter, *Hall*.
  - The wall is hand-laid: six courses of chamfered blocks, no two the same, each a touch out of line, ragged at both
    ends, a block or two gone from the top course, mortar set back between.
  - Its stone is the Welcome arch's *Stone grey*, weathered darker (*Stone grey, weathered (the hall)*: its colour
    times 0.55, everything else as it was). Next to the bright arch stone the iron read black once tinted.
  - The lanterns are **one lantern drawn three times**: linked copies of the Shield's lanthorn in *Hall lantern (one,
    drawn three times)*, hung by empties. Each empty's *Unlit* is read by the glass (an *Instancer* attribute), so
    each lights on its own. Change the lantern and all three change. Unlit, its horn is milky, not black (black read
    as a window).
  - Four marks: *unlit*, *one lit*, *two lit*, *three lit*. In each lit mark the newest lantern catches like the
    Shield's (weight.py's flame, its own flicker each) and is nudged on its hook.
  - It's drawn twice as wide as it is tall, at the Shield's scale, and exported at 80 px tall (160 wide). At 96 its 2x
    strips were over budget (471 KB): the wall's stone is in every frame.
- **Sealed, the barred door**, three new Shield marks' clips from linked copies of the Welcome doors:
  - *applying (doors shut)*: the doors swing shut against the frame and knock (Open, a push and a bounce); the bar
    stands on its pin at the right jamb;
  - *applied (barred door)*: the bar falls across the doors about its pin like a rod (3g/2L), clangs into the catch
    at the left and gives back a little, twice;
  - **Undo** is applying's **-undo** clip: the bar is lifted out of the catch and swung back up onto its pin. It's
    keyed on frames 400 to 436, apart from every other clip, and ends on applying's still. Clips are named by what
    happens (ADR-0057 §5); *-undo* is the first besides *-arrive* and *-idle*.
- **Play**: *play (doors flung open)*: both leaves thrown open harder and faster than Welcome's push, knocking the
  wall and settling. The doorway blazes (1.6 times Welcome's), and its light pours out longer and wider across the
  ground.
- **Exported** (*export_all.py*): 352 masks, 114 of them new. Every clip ends on its still, and the undo on
  applying's. The 2x strips: applying 133 KB, applied 60, undo 69, play 154, the hall's 325 to 341, all within 400.
  *audit_build.py* now counts an instanced piece once for each hanging: the Hall is 7,926 of its 12,000 triangles,
  and the Shield's heaviest mark is now applying, 8,864.
- **Nothing else changed**: all 238 masks from before are within 1 level in 255 of the last export, but for one edge
  of the bare signpost (3 levels of alpha).
- **Found on the way**: the intermittent bad render Pass 24 found struck twice more, out of five full exports. Once
  the bare *needs a look* nail came out black (no check caught it; the mask comparison did). Once the small Banner's
  finials came out black (the crest clip's check caught it). Each time the next run was right. Every object it has
  hit was switched on between two renders, and Pass 23's *Built properly* turned on Cycles' *persistent data*, which
  keeps the scene between renders: the first thing to test. Until it's found, compare each export with the last good
  one before trusting it.
- *rig_moments.py* runs *rig_idle.py* first (so all the passes before it), then makes everything tagged *Pass 25*
  again, so it can be run on top of later passes. The renderers know the Hall is wide; *render_clips.py* renders the
  undo clip after the loops.
- Backup, on the owner's machine only: `marks.before-pass25.blend`.

## Pass 26: A backdrop for each look
Pass 22's atmosphere made real, behind the header only.
- One scene per look, modelled and rendered as grey masks the look tints: mist at a forest's edge for Witch of the
  Wilds, slow embers for Blood and Shadow, drifting wisps for The Fade. None for Korcari.
- A slow seamless drift, 8 seconds or more, and a still.
- A custom look's own background picture (ADR-0017) replaces it.
- The test: the header's words and *Play* stay the first thing you read.

**Done (2026-12-01)**, previewed on the private *Pass 26 Backdrops* page, which drifts each look's band behind a mock
of the header at real size, tinted the app's way, with the contrast check live.
[ADR-0058](../../docs/adr/0058-a-backdrop-for-each-look.md) (Proposed) says how a backdrop is drawn, as Pass 22 asked.
- **Three still layers a look, and the app drifts them.** A strip of frames was 8 to 20 MB a loop (Pass 22), so each
  look is three stills, far, the air and near, each one tile of a band 1024 by 64 (2048 by 128 at 2x) that repeats
  sideways. The app slides them past each other slowly, the near one faster than the far: far 2, near 4 and the air
  6 px a second. The embers rise instead. With no frames there's no seam in time, and none in space: each tile meets itself.
- **What's in them**, all built by *build_backdrops.py* from Pass 22's pieces (the fir, the stone), moved into
  *atmo_kit.py* so both builds share them:
  - *Witch of the Wilds*: three rows of firs, lit from the top left; mist lying low in long banks, lit by a low sun
    behind the trees; nearer firs, their tops above the band.
  - *Blood and Shadow*: a keep's curtain wall the width of the tile, broken down in places to a stump with rubble
    where it fell, merlons knocked out, and two round towers fallen in, one side lower; smoke rising behind it, lit
    from below by the fire; embers; rubble near.
  - *The Fade*: islands adrift, small and far, larger and near, each with its torn-off underside; thin wisps in
    sheets and patches.
- **How it repeats**: everything in a layer is drawn once, from 0 to 128 m, in a collection that's in no scene, and
  empties hang it a tile to either side. The air's noise goes round a circle once a tile. The camera looks straight
  on (orthographic) and renders 256 px past the tile's edge; *export_backdrops.py* checks the overlap is the tile's
  start again (8 px blocks, so render noise averages out: the seams differ by 0.003 at most, 0.006 allowed).
- **Readable first**: tinted with hard light (ADR-0052 §3) over one of the look's colours, never red, at a strength
  below 1. At ADR-0058's strengths every look keeps the header's words and its status line at 4.5:1 or better over
  the band's brightest part (the 98th percentile), without the app's check stepping in. Witch of the Wilds' far firs
  and mist are the faintest (0.18 and 0.22): its status line colour has the least room. An error in the status line
  (`DangerText`) is the exception: over the band it reads at 3.7 to 4.3:1, so the band dims while an error shows (to
  70%, 88% and 64% of its strength in Witch, Blood and Fade) and comes back after (ADR-0058 §5).
- **Exported**: 18 masks, `backdrop-<look>-<layer>@64.png` and `@64@2x.png`. At 2x a look's three come to 511 KB
  (Witch), 466 KB (Blood) and 320 KB (Fade), within ADR-0058's 600 KB; the smoke and the mist are most of it.
- **What the first tries got wrong**: a haze box over the far trees and the smoke at first density filled the whole
  band, an opaque block behind the words; the mist was a flat white stripe; the keep's wall with even merlons and
  square towers read as a city skyline. The first seam check compared single pixels and failed on render noise.
- **Found on the way**: the bad render struck again in this pass's full export: every small Shield's iron rim black
  (54 masks), as in the bad-render task's run02. Nothing here changes marks.blend, so only the 18 backdrop masks were
  installed; the clone keeps Pass 25's good marks. The backdrop scenes keep persistent data off, and each layer is its
  own scene, so nothing is switched on between their renders.
- It takes the place behind the header `ART-NOTES.md` gave the tooled-leather band (Pass 11), which nothing uses yet;
  the band waits for another.
- **The owner's answers** (2026-12-01): the backdrop holds still while the headline's flame burns (ADR-0058 §4, as
  written), so on Home it drifts only when nothing else moves. Each look's strengths stay as ADR-0058 has them,
  and each look keeps its scene. The backdrop takes the place behind the header, and the leather band waits for
  another.

## Pass 27: Pictures for empty places
Small scenes (about 120 px) where a list or a page is empty, from the same set, with the words still saying it.
- **No mods yet**: an empty rack.
- **Nothing overlaps**: two banners hanging side by side.
- **No backups yet**: an empty chest, lid open.
- **No game found yet**: the Welcome doors, closed.

**Done (2026-12-01)**, previewed on the private *Pass 27 Empty Places* page, which shows each picture on an empty
panel at its real size with its words, in each look, quiet or gold, and the 2x masks up close.
- **The owner's call: the sign people expect, made the set's way.** The first four (an empty rack, two banners hanging
  apart, an empty chest, the Welcome doors shut) fitted the set but not the places: in a mod manager people expect a
  box for "nothing added", pieces that fit for "no clashes", an archive for backups and a compass or magnifier for
  "not found" (what design systems such as SAP Fiori, Salesforce Lightning and eBay's use; mod managers like Vortex
  show words only). From a few ideas for each, she picked these (after a first look, a Gothic bookcase in place of a
  crate, and two keys in two locks in place of a dovetail joint, since mods come as packages and overrides):
  - *No mods yet*: an oak Gothic bookcase, two bays under pointed arches, pinnacles on its crown, its shelves bare
    against a darker walnut back; tipped a little toward you, so you see down onto the empty shelves.
  - *Nothing overlaps*: two iron padlocks hanging side by side from their straps on an oak board, a round one and a
    square one, each with its own key in it, a round bow and a diamond bow: each in a place of its own.
  - *No backups yet*: a ledger lying open on blank pages, walnut boards, a quill across the right page and an iron
    inkpot by its corner.
  - *No game found yet*: a compass resting on a map folded in three, opened out with no mark on it.
- **A fifth starter, *Places***, beside the Hall, made by *rig_places.py* (it runs *rig_moments.py* first, so every
  pass before it). It has no body, so nothing sits behind a scene, and no `-small` or `-bare` drawing: Korcari shows
  the words alone, as it has no ornaments but the headline marks (ADR-0052 §6). Each scene is fitted into the same
  square, 1.7 m of the 2 m frame. The ledger and the map lie flat, seen from above as on a table. The scenes are
  built by *build_places.py*, which *rig_places.py* runs.
- **Parchment**: the banner's linen at 0.6 of its brightness (*Parchment grey (pages and the map)*), for the pages,
  the map and the compass's face. At the linen's own brightness they tinted almost white next to the oak and iron.
- **Exported**: `place-<name>@120.png` and `@2x`, shaded against the plain shield (the same oak, iron and light).
  7 to 12 KB at 1x and 22 to 38 KB at 2x; the heaviest scene, the keys and locks, is 4,772 triangles against a
  12,000 budget. The four pictures match renders made with persistent data off. The last export hit the bad render
  again (the 54 small Shield masks with black rims, as in Pass 26), so only the 8 place masks were installed and the
  clone keeps its good marks; the export before it was clean, every earlier mask within 8 levels in 255.
- **What the first tries got wrong**: the round lock and the compass case were hollow rings (a cone's ends are open
  unless asked for); the diamond bow came out round (a smooth curve through four points), so it has straight sides;
  "two keys, two locks" kept its comma in the render's file name, which the export couldn't find.
- Each picture needs its own roadmap task, which also writes its words (only *No mods yet* has them today).
- **The owner's answers** (2026-12-01): the pictures are tinted quiet, with `TextSecondary`, the secondary text's
  colour, so they sit back behind the words. The four scenes stay as they are. Korcari shows the words alone.

## Pass 28: Your crest (the parts kit)
The kit first (the owner's go-ahead, 2026-12-07); the crest in the App waits for its ADR and a place on the roadmap
(P2.12-01, proposed, after 1.0; see *Your crest* below).
- Shield shapes from the Shield's family, the divisions as vector shapes, the charges from Pass 13's family (keys,
  hammers, wheels and more), and the headline marks hanging on it.
- Every part reads at 24 px, and any crest made from the kit looks like the set.

**Done (2026-12-07)**, previewed on the private *Pass 28 Your Crest* page: a crest maker that puts the real masks
together the app's way, from a profile's name or by hand, in every look, at 32, 48 and 128 px, in a mock header.
- **Four shapes**, each a *field* (what the division's two colours fill, under its own light and shade) and a *rim* laid
  over it, so a division never covers the iron:
  - the heater: linked copies of the Shield's plain body;
  - a round shield and a kite, new, made the same way: a flat oak field and an iron band a tenth of its size;
  - the banner: linked copies of the Banner's plain body, its cloth the field, its crossbar the rim.
  Every shape is framed the same way, square on its whole outline with a little room, so a division drawn over that
  square meets every shape alike.
- **Ten divisions as vector shapes** (`crest-divisions.json`): plain, per pale, per fess, per bend, per bend sinister,
  quarterly, per chevron, per saltire, a chief and a pale. Each is the part that takes the second colour, in a unit
  square over the shape; the field's mask clips it.
- **Eight charges**: an oak leaf, new (rounded lobes, its stalk and a midrib, in the marks' walnut); and the lantern,
  the candle, the open door, the signpost, the key, the hammer and the wheel, the marks the set already draws bare.
- **Colours from the look**: two metals (the look's gold, its silver) and three colours (its accent, its second accent,
  black), a metal always beside a colour, and the charge in the one it doesn't sit on, as heraldry keeps it so a crest
  reads from far off. The rim takes the look's strong border, iron. Korcari draws it flat. The same name always
  makes the same crest; *Try another* rolls again.
- **Made by** *rig_crest.py* in marks.blend, into *Crest kit (Pass 28)*, past every starter (from x = 11), so no mark's
  frame sees it; *render_crest.py* renders it with only the kit shown and persistent data off, and puts everything
  back. *export_crest.py* writes `crest-<shape>-field` and `-rim`, and `crest-charge-<charge>`, at 32, 48 and 128, 1x
  and 2x, shaded against the plain shield like the marks.
- **What the first tries got wrong**: the round shield began as copies of the Roundel's oak targe, whose boards are cut
  round by a cutter that isn't rendered, so they came out as a square of boards on its point; and the heater and banner
  copies were first left where their originals stand, inside every Shield and Banner mark's frame, which the export's
  clip check caught (*Ready*'s clip no longer ended on its still).
- **Sewn on the banner** (the owner's word, 2026-12-07: the solid charges looked stuck on to the linen): every charge
  has a stitched drawing as well, as the Banner's own crests are, flat wool pieces each a hair above the last, edged in
  cord (*stitched_charges.py*). The lantern, candle, door, signpost and oak leaf are cut as new pieces; the key, hammer
  and wheel are copies of the Banner's own, freed from its cloth's drape and wind. The couching stitches are left off,
  as on the Banner's crests since *Built properly*. The banner takes the stitched charges; the heater, round shield
  and kite keep the solid ones, which suit wood and iron.
- **Part of the cloth** (the owner's word, 2026-12-07: sewn, they still looked to float on top): each stitched charge
  was laid where the crest maker shows it and raised onto the hanging cloth as it rendered, with the cloth a shadow
  catcher for its shade, and its wool lit half from within. Better, but the owner's next word was that an artist would
  go much further, and that some fold shades looked like a line drawn through the charge. That work is Pass 28 in
  stages, as the crest is custom art people will look at closely:
  - **28a, sewn into the cloth** (below, done);
  - **28b, what reads up close** (below, done; re-scoped on the owner's word, 2026-12-07);
  - **28c, light and colour** (below, done);
  - **28d, the whole check** (below, done).
- **28a, sewn into the cloth** (the owner's go-ahead, 2026-12-07), previewed before and after on the private *Pass 28a:
  Sewn into the cloth* page:
  - **Why the line**: the crest's wool was the Banner's (grey 0.3), made for dark charges on pale linen. Shaded
    against the plain shield like every mask, it sat below the middle, so hard light drew every charge darker than the
    colour chosen and doubled its fold shade, to black at the darkest. And the banner's folds were narrow pleats on a
    2 cm grid, lightened at render time, so each met the charge as a crease.
  - **The wool is as light as the linen** (*Wool grey (the crest's charge)*, 0.75, a little sheen; the Banner keeps
    its own), as two cloths dyed differently are, so both meet the light alike and the tint shows each at its colour:
    the charge's middle tone is now the linen's (0.69 and 0.70) and its darkest fold about the linen's (0.24 and
    0.20, where it was 0). The glow from within is gone.
  - **The cloth hangs with the charge sewn on** (*sew_into_cloth.py*): for each charge the kit's banner is settled
    again as *rig_banner_drape.py* settles the Banner, but five times stiffer where the wool doubles it, so the folds
    soften round the charge and run through it. Each settling is the cloth's shape key *Hanging (charge)*; the kit's
    cloth has its own mesh for them, drawn whole and smoothed once rather than lightened. Twice as stiff looked more
    like cloth but bent the wheel's spokes into curves and the lantern's ring out of round.
  - **The charge follows the cloth**: cut every 8 mm and bound to the flat cloth (Surface Deform), it follows the folds
    in all three directions. The gather draws it in, so it is laid a little wider first, until it hangs its size and
    where the crest maker shows it (within 3%).
  - **One hanging, two masks**: *render_crest.py* draws the banner's field with that charge's folds and shade (the
    charge unseen by the camera but casting its shade, so the field is whole under it: a hole cut for it left a dark
    seam where the two soft edges met) and the charge with the cloth a holdout (not drawn, but shading it), both in the
    plain banner's frame, so its rim lies over them. The charge's shade now falls in the field's own colour, not a grey
    laid over it. The charges stay flat in the file and hang only while it renders.
  - **marks.blend** grows from 1.6 to 2.1 MB (the eight hangings); a render of the kit takes about six minutes.
- **28b, what reads up close**, its findings on the private *Pass 28b: What reads up close* page. At 128@2x, the
  biggest the crest shows, a pixel is about 5 mm of banner: the cord is about a pixel wide and a couching thread a
  third of one. Each detail planned was tried on the lantern, rendered at four times the size and brought down the
  export's way:
  - **left out**, and why, unless the crest is ever shown much bigger: padding under the wool (the cord covers every
    edge it rolls), couching stitches (bristles close up, a muddy dashed outline at 256, as Pass 14 found on the
    Banner), a twisted cord (under a pixel), felt and linen texture (the same), and the seam's pucker (at 3% it
    wrinkled the cloth and broke the charge; at 1% it didn't read and put the signpost 4% off its size);
  - **made**: the kit renders at four times the scene's size (*render_crest.py*, *SUPER*) and the export brings it
    down, each mask pixel the mean of 16, so cords and edges come out crisp and the folds smooth: the one change
    that showed at 128. It takes about three minutes more. The round outlines are cut finer (a ring 48 sides, not
    20: the lantern's ring showed its corners in the cord; the flame 40, an arch 24) and every cord is rounder
    (*CORD_ROUND*, three steps a quarter, not one: four times bigger, the flats showed).
- **28c, light and colour** (the owner's go-ahead, 2026-12-07; 0.45 her pick from the measures and the side-by-side
  sheets). Every crest drawn in all three looks with tints (Korcari is drawn flat), every charge on the banner and the
  heater in every pair of a metal and a colour, measured as the app draws it: how far a fold's shade falls below its
  middle (CIE L\*, the median less the darkest 2%) and the contrast between the charge's and the field's middles.
  - **Each part toned against itself** (*export_crest.py*): ADR-0052 §3 makes 50% the middle of one fixed render per
    piece, and the kit had used the plain shield's. The linen sat far above that middle and the bare charges below
    it, so a banner's two colours washed out together and a gold charge came out dull: 125 of the 240 banner pairs
    whose colours allow 3:1 fell below it, and 71 on the heater. Now a shape's field and rim, and a charge, are each
    toned against their own render, and the banner's fields and sewn charges against the plain banner's field (one
    cloth; the wool is as light as the linen). Below 3:1: 32 on the banner and 4 on the heater, every pair at 99% of
    the contrast its flat colours allow.
  - **A soft fill** (*render_crest.py*, *FILL*): a sun from the eye, soft (40°), at 0.45 of the key's strength,
    reaching the kit alone (light linking), so no mark, scene or backdrop changes. The banner's deepest fold fell
    from 92 L\* below its middle to 48 (median 61 to 31), the line through the fold the owner saw; pairs below 3:1 fell
    to 3 on the banner. Tried at 0.3, 0.4, 0.45, 0.6 and 1: at 0.6 no pair fell short, but the pleats all but went
    and the banner read as flat felt; 1 is flat.
  - **What the colours can't do**: some pairs miss 3:1 even as flat colour, so no lighting can fix them: gold beside
    green or the accent in Witch of the Wilds and Korcari (1.8 and 2.8 flat) and gold beside green in The Fade
    (2.8). The three that miss it as drawn are a silver key, candle and hammer on Witch's green (2.82 to 2.87).
    They stay, in every look (the owner's word, 2026-12-08; see 28d).
  - **Left for 28d**: seven of the eight bare charges are the marks' own renders, not lit by the kit's fill; the
    candle's holds the deepest shade in the kit (93 L\* below its middle).
- **28d, the whole check** (started 2026-12-07), on the private *Pass 28d: The Whole Check* page: every charge on every
  shape and every division on every shape, each in all four looks at 128, 48 and 32, in any of the twelve pairs of a
  metal and a colour, with each crest's contrast measured as the page draws it (its charge's middle against the field
  part it stands out from least) and those under 3:1 marked:
  - **Over a division**, the crest maker gives the charge the metal the field doesn't use, which leaves it metal on
    metal over one half: all 144 division crests read soft that way (1.3 to 1.8:1), in every look and pair. The sheet
    offers the charge counterchanged instead (the opposite colour on each half, as heralds often draw it): in accent
    and silver none read soft (3.8:1 the least), and in Witch's green and silver, 3.1 as flat colours, 27 still do.
  - **Plain fields**: in accent and silver every charge on every shape reads (4.4:1 the least); in Witch's green and
    silver four fall just short (2.8 to 3.0).
  - **Over a division, both** (the owner's word, 2026-12-08: keep what's there as an option, and add the
    counterchange): the crest maker offers the charge *counterchanged* (each part's charge in the other part's colour)
    or *the other metal* (one charge in the metal the field doesn't use). Counterchanged comes first, as it reads on
    both parts; on a plain field the choice is greyed out.
  - **The soft pairs stay in every look** (the owner's word, 2026-12-08): gold beside green or the accent in Witch of
    the Wilds and Korcari, and gold beside green in The Fade, can still be chosen; the sheet marks them as reading
    soft.
  - **Nothing looks wrong** (the owner's word, 2026-12-08): Pass 28 is done.
- **Exported**: 192 masks, 1.1 MB (1.3 after 28b, 1.4 before): four shapes' fields and rims and eight charges at
  32, 48 and 128, and for the banner each of the eight sewn charges with its own field (`crest-banner-field-<charge>`),
  the wool alone at 32 and 48 and whole at 128, all at 1x and 2x. Of the 522 masks from before, only the banner's (its
  eight stitched charges, its plain field, and its rim by a few edge pixels, the smoothed cloth moving the frame a
  hair) moved more than 8 levels in 255. 28b's sharper renders then moved every crest mask, by under a level on
  average and only at the edges; 28c's toning and fill moved every crest mask. No other mask moved.

## The window's own kit, and company (Passes 29 to 34)
Every piece so far is a mark or a scene; the window itself (its frames, buttons, tabs and icons) is still the Kenney
border pack and plain controls. These passes make the window's own parts from the same set, then a companion and its
sounds, so the mock passes (`docs/MOCK-PASSES.md`) can draw the whole window from our own art. Planned 2026-12-02 on
the owner's word: the window kit, page emblems, the familiar and sound.

## Pass 29: The window kit, frames
- **Made**: nine-slice grey masks (ADR-0052 §3) for a card, a panel, a sheet, the header's lower edge, the change
  banner, and a divider with a knot at its middle. Corners 16 px for cards and 24 px for sheets, at 1x and 2x; the
  edges repeat rather than stretch, so a long card's edge stays the same grain.
- **The test**: no seam at 100%, 150% and 200% display scaling, in every look and one custom look; a screen of 70 mods
  (`RealScaleLibrary`) squints no busier than today's.
- **Korcari**: hairlines drawn as vectors, no masks.
- **Out of it**: a Proposed ADR, *The window kit*, amending ADR-0026 §4 and §5: the Kenney pack, its notice and its
  licence file go.
- **Shows**: every card and sheet in the window.

In stages, as the frames are on every page:
- **29a, three frames to choose from** (below, done);
- **29b, the pick made for every piece** (below, done): the card, the panel, the sheet, the header's lower edge, the
  change banner and the divider with its knot, exported at 1x and 2x by `export_all.py`, within a triangle budget;
- **29c, the test** (below, done): no seam at 100, 150 and 200% in every look and a custom one, the screen of
  70 mods squinted, and Korcari's hairlines;
- **29d, the window kit's ADR** (below, done).

**29a, done (2026-12-08)**, previewed on the private *Pass 29 Frames* page: each frame tinted live by the look, cut
as the window would draw it, beside today's frames, at 100, 150 and 200%, on a Mods screen of 70 mods with the preview
sheet over it (cards and sheets can wear different frames), squinted, and up close with its edge repeated.
- **Three frames**, each at a card's size (a 16 px corner) and a sheet's (24 px):
  - *gilt rules*: a broad rule at the edge and a fine one inside it, mitred, with a lozenge in each corner: the gilded
    tome's double rule, tooled;
  - *smith's iron*: a forged strap round the edge, a square plate at each corner held by one rose-head nail: the
    clasp, brought down to a card, in the set's own iron (*Smith's iron* and the *Rose head nail*, linked from
    `materials.blend`);
  - *stitched leather*: a binding folded over the edge and mitred at the corners, saddle-stitched along its middle,
    four stitches to a card's repeat and six to a sheet's.
- **Made by** *rig_frames.py* in the new `frames.blend`, which links the light from `rig.blend` like every piece;
  *render_frames.py* renders each alone. A frame is four strips running round it the same way, each strip's surface
  repeating along its own length (*Repeats along the edge*: the coordinates wrapped round a circle), and two corners
  and three repeats a side, so the export cuts a corner and the middle repeat, and the window lays that repeat along
  any length without a seam (whole repeats, eased to fit, as CSS's `border-image: round` does).
- **What the first tries got wrong**: the leather's stitches sat on it like grains of rice, and the leather was flat;
  they are now sunk to half their depth, the thread darker, the binding rounded over the edge.
- **Gilt cards, iron sheets** (the owner's word, 2026-12-08): the many cards keep the quiet gilt, and a sheet, which
  comes up only for a moment, wears the iron. The leather goes. The corners stay as drawn, the lozenge and the plate
  and nail, as nothing was said against them.

**29b, done (2026-12-08)**, on the same page (its second version): the window drawn whole, its header, a change
being made, Mods with the divider under its title, cards with a panel inside one, and the preview sheet over it,
beside today's lines, in every look and a custom one, at 100, 150 and 200%.
- **Six pieces** in `frames.blend`, each its own collection: gilt rules on a *card* (as 29a) and along the *header's
  lower edge*; one gilt rule and no corners on a *panel*, so it sits back from the cards; a *divider* under a page's
  title, a fine gilt rule with a knot of two rings passing through each other and a lozenge either side, as on the
  cards' corners; and the smith's iron on a *sheet* (as 29a) and along the *change banner*, which shows only while a
  change is being made, like a sheet.
- **The export**: `export_frames.py`, run by `export_all.py`, writes `frame-card@16`, `frame-panel@16`,
  `frame-sheet@24`, `edge-header@6`, `edge-change-banner@6`, `divider-knot@12` and `divider-rule@12`, each at 1x and
  2x. A frame is cut as a nine-slice (its corners, and the middle period of each edge between them); an edge is one
  period; the divider is its knot with the rule through it, and one period of rule. The gilt is shaded against the
  card's render and the iron against the sheet's, so each is one tone wherever it shows. Every drawing is within
  4,000 triangles (`audit_build.py`; the divider, the heaviest, is 1,860).
- **Each repeat is checked as it's exported**: its last column must meet its first as smoothly as its own neighbouring
  columns meet, to within the backdrops' limit, or the export stops. It caught the iron: the *Smith's iron* group
  dents each part in that part's own space, not in the coordinates fed to it, so the strap's dents didn't repeat.
  `materials.blend` now has *Dents follow the Coordinates*: at 0, as every piece so far has it, nothing changes (every
  other mask is within a level of before); the window kit's repeating iron sets it to 1. Routing the dents through
  the coordinates for everyone was tried first and moved the Shield's marks, which dent in the Shield's space.
- **Exported**: 14 masks, 39 KB.
- **The change banner keeps the iron** (the owner's word, 2026-12-08). The divider's knot and the panels' one rule
  stay as drawn, as nothing was said against them.

**29c, the test (2026-12-08)**, on the same page (its third version), with a *Strength* switch:
- **No seam, anywhere**: each repeating piece is laid along an awkward length at 100, 150 and 200%, its repeats eased
  to fit, tinted in Witch of the Wilds, Blood and Shadow, The Fade and a custom look. Every join of the 72 steps at
  most 0.3 levels in 255 more than the piece's own neighbouring columns do.
- **Drawn as one tiled brush**: the first try drew each repeat on its own at its eased, fractional place, and every
  join showed a seam of up to 35 levels, a half-covered pixel where two repeats meet. CSS's `border-image` and a
  tiled brush sample across the wrap and show none, so the window must draw each edge as one tiled brush, never one
  image per repeat (for P2.11-04 and the window kit's ADR).
- **Korcari**: no masks; a frame is a 1 px hairline in the look's strong border colour, 4.0:1 against the surface.
- **The squint fails as the plan wrote it.** With a 3 px blur, the Mods screen of 70 mods steps from pixel to pixel 74
  to 89% more than today's (Witch 0.89 to 1.55 levels, Blood and Shadow 0.89 to 1.57, The Fade 0.90 to 1.71); 38% more
  with the frames at 60% opacity, 19% more at 40%, 46% more tinted in the border colour instead of the gold. Today's
  frames are 1 px lines, so any frame you can see is busier. The strength would be the window's ornament opacity (1
  today, 0 in a look with no glow, as Korcari), not the art.
- **Full strength, and the window may be busier** (the owner's word, 2026-12-08): the frames stay at full
  ornament opacity. The test becomes that the words stay what you read first, not that a squint is no busier.

**29d, done (2026-12-08)**: [ADR-0059](../../docs/adr/0059-the-window-kit.md), *The window kit, its frames*,
Proposed, amending ADR-0026 §4 and §5: which piece wears gilt and which iron, the masks tinted by `Heading` at full
ornament opacity, Korcari's hairlines, the corners as drawn and the edges repeated whole as one tiled brush, the
export's seam check, and the Kenney pack, its notice and its licence file going with P2.11-04. Passes 30 and 31 add
the controls and the emblems to it before the owner accepts it. **Pass 29 is done.**

## Pass 30: The window kit, controls and their states
- **Made**: the main, plain, quiet and danger buttons; the switch with its gem knob; tabs; the scrollbar; a progress
  band; a check box, a radio button, a text field and a dropdown. Each in every state: at rest, hovered, pressed,
  focused, disabled, on and off.
- **The focus ring stays a vector**, so it keeps 3:1 against anything (ADR-0016).
- **The test**: every state told apart with motion off and in Korcari; red only for danger.
- **Out of it**: the same ADR as Pass 29.

In stages:
- **30a, three ways to choose from** (below, done);
- **30b, the pick made for every control**: the scrollbar, the progress band, the text field and the dropdown too,
  at today's sizes, exported at 1x and 2x by `export_all.py`, within a triangle budget (below, done);
- **30c, the test**: every state told apart with motion off and in Korcari, red only for danger, at 100, 150 and
  200% (below, done);
- **30d, added to ADR-0059** (Proposed) (below, done).

**30a, done (2026-12-08)**, previewed on the private *Pass 30 Controls* page: the main, plain, quiet and danger
buttons, the switch, the check box, the radio button and the tabs, each at rest, pointed at, pressed, with the
keyboard on it and disabled, tinted live by the look beside today's, at 100, 150 and 200%, and on a gilt card and the
iron preview sheet.
- **Three ways**:
  - *inlaid*: today's fine lines stay; only the jewels are drawn, a rose-cut gem for the switch's knob, a smooth
    cabochon for a chosen radio button, a gilt wire tick, and a gilt lozenge under the open tab;
  - *gilt-edged*, as the cards: a gilt rule round every button (two round the main one), the check box, the radio
    button and the switch's groove, the gem in a gilt bezel, a gilt rule with a lozenge under the open tab;
  - *iron-bound*, as the sheets: the smith's iron strap instead, a rose-head nail at each corner of the main button,
    the gem in an iron boss, an iron bar with a nail under the open tab.
- **Made by** *rig_controls.py* in `frames.blend`, below the frames, with *rig_frames.py*'s own helpers. A button is
  cut for a nine-slice as a frame is (8 px corners, the middle 8 px repeated), and passes the frames' seam and
  corner checks; the rest are drawn whole at their one size.
- **One mesh to a rule**: the first tries built each rule from straight pieces and corner arcs, and each piece was
  rounded at its own ends, so a notch showed at every join. Each rule is now one mesh, and its surface repeats every
  period along x and y alike (*Repeats both ways*: the coordinates laid round a torus), so its sides repeat whichever
  way they run.
- **Pressed** turns the drawn edge half round, so its light comes from below and the button reads as pushed in. The
  keyboard's ring stays a vector, and Korcari keeps today's lines.
- **Each control follows its frame** (the owner's word, 2026-12-08): gilt on a card and everywhere else in the
  window, iron on a sheet and the change banner. Pressed (the edge turned half round) and the two jewels (a cut gem
  for the switch, a smooth stone for a chosen radio button) stay as drawn, as nothing was said against them.

**30b, done (2026-12-08)**, on the same page: every control drawn twice, gilt and iron, at today's sizes, and each
shown in every state beside today's, on a gilt card and the iron preview sheet, in every look and a custom one.
- **The pieces**: the main and plain buttons, the switch's groove and knob, the check box and its tick, the radio
  button's ring, the open tab's marker, the dropdown's chevron, the scrollbar's thumb and the progress band's
  groove, each as `<control>-gilt` and `-iron`, and `radio-dot`, the chosen radio button's stone, the same in both.
  The quiet button has no edge, and danger is the plain button's edge tinted the look's danger colour.
- **The text field and the dropdown** take the plain button's edge turned half round, tinted the quieter
  `BorderStrong`, so they read as sunk in; the dropdown adds the chevron.
- **The scrollbar's thumb** is a solid gilt rod. In iron it's a strap round the raised surface the window fills: a
  solid iron rod, wider than any strap, shaded in a slow wave that doesn't repeat with its surface, and its repeats
  met with a step the export's check stopped.
- **Cut** as the window draws them: the buttons as frames are (8 px corners), the tab's marker as the divider is, the
  thumb and the groove as three-slices (two ends and the 8 px between, along the longer side), the rest whole.
  50 masks, 75 KB. For the solid iron thumb, the export's corner check had compared each cut's row means; with the
  thumb a strap, the review put back the pixel-by-pixel check, which every cut passes (worst 0.0035 of 0.006).
- **Smith's iron**: *Dents follow the Coordinates* now moves its fine grain too, not only its dents, so a repeating
  piece of iron repeats all through. At 0 nothing changes: every mask outside the kit is within one level in 255 of
  Pass 29's, and the frames, edges and divider are the same to the byte.
- **Triangles**: each control within the kit's 4,000; the heaviest, the gilt main button, is 1,728.
- **Both kept** (the owner's word, 2026-12-08): text fields and dropdowns sunk in, and the drawn thumb, a gilt rod
  and an iron strap.

**30c, the test (2026-12-08)**, on the same page (its third version):
- **How**: the page's every control in every state, opened headless in Edge for each look (Witch of the Wilds, Blood
  and Shadow, The Fade, a custom look and Korcari) at 100, 150 and 200%, each cell's place read once the fonts are
  in. Two states are told apart when the area whose colour changes at a glance (CIELAB delta E 10 or more; 2.3 is
  the least anyone notices) is at least a ring 1 px thick round the control. The keyboard's ring is held to WCAG
  2.4.13 instead: a 2 px ring changing by 3:1. A first try held every state to 3:1, and today's window failed it
  nearly everywhere: being pointed at, pressed and can't be used are changes of tone, not lines.
- **At least as well as today**: of 1,632 pairs in the four looks with art, the kit tells 1,005 apart better than
  today, 205 less, and none falls below the bar where today is above it. The text field and the dropdown now show
  being pointed at; today's don't.
- **Every control glows when pointed at**, not only the buttons and the switch: Blood and Shadow's pointed-at colour
  (`FocusGlow`, #D4A86A) is within a delta E of 5 of its gold (`Heading`, #C9A96E), so a gilt edge that only changes
  colour shows nothing there, nor did today's on check box. With the glow, being pointed at clears the bar in every
  look. For P2.11-05: being pointed at never rests on the tint alone.
- **Pressed** clears the bar from pointed at, where every press starts. From at rest it doesn't, today or in the kit:
  a gilt rule looks much the same turned half round (at most 0.4 of the bar on the small controls), iron a little
  better (up to 0.8).
- **Red only for danger**: none anywhere else, in any look, state or scale; every danger control carries at least
  8.9 rings of it. A first count found red at the letters' edges: headless Edge smooths text with LCD colour fringes,
  so the test turns that off.
- **Motion off**: no state moves, so turning motion off changes none.
- **Korcari** draws no art, so its controls are today's to within 0.02: being pointed at shows as a 1 px line
  changing colour, under the bar at 150% (0.67), as today. The keyboard's ring round the switch is 0.95 of WCAG's bar
  in every look, as today: it's the window's line, the same with the kit or without.

**30d, done (2026-12-08)**: [ADR-0059](../../docs/adr/0059-the-window-kit.md), now *The window kit, its frames and
controls*, still Proposed. It adds each control following its frame, with a table of every control's drawing, masks
and tints; the cuts; the states (pointed at tinted and glowing on every control, pressed as the edge turned half
round, the keyboard's ring and Korcari as today, nothing moving); 30c's test; what P2.11-05 builds and tests; and the
choices the owner made along the way. Pass 31 adds the emblems and icons before the owner accepts it. **Pass 30 is
done.**

## Pass 31: Page emblems and small icons
- **Made**: an emblem for each of the six tabs, at 20 px (the tab) and 32 px (beside the page's title); icons at 16 and
  20 px: search, filter, sort, undo, warning, information, opens outside, folder, close and the like. The small drawing
  only (ADR-0052 §4).
- **The test**: each reads at 16 px, no two share a silhouette, and every tab keeps its word, for screen readers and
  for anyone who reads words first.
- **Out of it**: nothing new to decide; the window kit's ADR covers it.

In stages:
- **31a, three ways to choose from** (below, done);
- **31b, the pick made for every drawing**: the six emblems at 20 and 32 px and every icon at 16 and 20 px, exported
  at 1x and 2x by `export_all.py`, within a triangle budget (below, done);
- **31c, the test**: each read at 16 px, no two sharing a silhouette, every tab keeping its word, in every look and
  Korcari, at 100, 150 and 200% (below, done);
- **31d, added to ADR-0059** (Proposed) (below, done).

**31a, done (2026-12-08)**, previewed on the private *Pass 31 Emblems and Icons* page: the tabs and a page's title,
every drawing at its sizes, and a card of 70 mods with its search, filter, sort, status icons, folder and close,
tinted live by the look beside today's, at 100, 150 and 200%.
- **The six emblems**, on a 32 px grid: a hall's gable for Home, a book with a clasp for Mods, a hammer over an anvil
  for Fixes, a coffer for Saves, an hourglass for History and a cogwheel for Settings.
- **Fifteen icons**, on a 16 px grid: today's eight (information, warning, error, done, lock, shield, move, minus)
  redrawn, and search, filter, sort, undo, opens outside, folder and close.
- **Three ways**:
  - *wrought*: round gilt wire, as the check box's tick; the closest to today's line icons;
  - *cast*: the same drawing with bolder lines, flattened into a relief, as if struck from a mould;
  - *medallions and lines*: each emblem cast in gilt on a small medallion of dark iron in a gilt rim, and the icons
    left as the window's own lines, drawn from the same drawings.
- **Made by** *rig_emblems.py* in `frames.blend`, below the controls, with *rig_frames.py*'s own helpers. Each drawing
  is a list of lines, arcs, dots and fills on its grid; Blender sweeps the lines as wire and the page draws the same
  list as vector lines, so the two cannot drift apart.
- **Colour**: every tab keeps its word; an emblem takes the tab's text colour, and the open tab's and the title's take
  the heading's. Every icon keeps today's colour where it has one (green for done, amber for a warning, red for an
  error, the accent for information); the plain ones are shown in the quiet text colour or in gold.
- **Korcari** shows each drawing flat, as it shows the marks; a medallion flat is only a disc, so there it shows the
  cast drawing.
- **Wrought** (the owner's word, 2026-12-08), for the emblems and the icons alike. The six subjects and the plain
  icons in the quieter text colour stay as drawn, as nothing was said against them.

**31b, done (2026-12-08)**, on the same page: every drawing wrought, from the kit's own export, in the tabs, beside a
page's title and in the card, beside today's, in every look and a custom one.
- **As pieces**: *rig_emblems.py* now builds each drawing once, wrought, as a collection with a *Piece* property, as
  the frames and controls are (31a's studies out), so `render_frames.py` renders it on its grid and the audit counts
  it.
- **Brought down to size** by `export_frames.py`: `emblem-<name>@20` and `@32`, `icon-<name>@16` and `@20`, each with
  `@2x`, toned as the cards' gilt. 84 masks, 151 KB. A render not on its grid stops the export.
- **Light**: the heaviest, the Settings cog, is 1,536 triangles of the kit's 4,000 a piece.
- **Nothing else moved**: the kit's other 634 masks came out the same, byte for byte.
- **The tabs at 20 px read** (the owner's word, 2026-12-08): each tab's emblem stays its 32 px drawing brought down.

**31c, done (2026-12-08)**, on the same page: every drawing at each of its sizes, in the colour and on the surface it
shows on, in every look and a custom one, at 100, 150 and 200%, opened headless in Edge, photographed and measured.
- **Each reads, 720 of 720**: beside each drawing, the same drawing as the window's crisp lines; along that line the
  gilt drawing keeps a pixel at 3:1 against its surface within a pixel's reach (WCAG 1.4.11), or at its colour's own
  contrast where that is less, for at least 98% of its length. The bar was 90%.
- **Korcari draws the lines**: shown flat, the wire's soft edges fell under 3:1 along its slopes at 100% (warning,
  filter, folder and lock, 80 to 86%). Korcari keeps today's lines for the controls (ADR-0059), so it draws the same
  drawings as crisp lines too, which pass as they are the measure.
- **Red only for an error**, in every look and scale. **Every tab keeps its word**, and the emblems carry no name of
  their own, so a screen reader reads the word alone.
- **Silhouettes**, on the masks' alpha (what any look draws), shared ink over all ink, every pair at each size and
  1x and 2x: no two emblems share more than they don't (the closest, the book and the coffer at 20 px, 0.42). Lock
  and shield are now far apart (0.15; today's icons share 0.57). Three icons share one round outline, as today's do:
  information and minus 0.84 (today's 0.81), error and minus 0.68 (0.61), error and information 0.65 (0.60).
- **Minus as a bare bar** (the owner's word, 2026-12-08): it now shares at most 0.29 with any icon, and reads in
  every look and scale. Information and error stay a round pair, as today's are, told apart by the mark inside and
  their colour. Only minus's four masks changed; the 84 are now 146 KB.

**31d, done (2026-12-08)**: [ADR-0059](../../docs/adr/0059-the-window-kit.md), now *The window kit: frames,
controls, emblems and icons*, still Proposed. It adds Pass 31's findings; the emblems and icons wrought, with a table of
every drawing's masks and tints; every tab keeping its word; *Korcari* drawing them as crisp lines; 31c's test; what
P2.11-06 builds and tests; and the owner's choices as alternatives. **Pass 31 is done.**

## Pass 32: The other pages, and the ideas left over
- **Fixes**: a small picture for each fix. Today there are two, the 4 GB patch and DXVK. (Left plain: see 32a.)
- **Saves**: how a backup looks. A backup has no states yet (kept or restored), so it has one picture.
- **History**: an undo mark for each entry, from the barred door's `-undo` clip (Pass 25).
- **Settings**: a small picture of each look.
- **Mods**, the two ideas for 1.0 no pass took yet: **banners in a row**, hung on a rail beside *Arrange* (the order
  mods load in, which you change; an add-in's priority is only shown, so the rail moved there); and **crossed
  banners** beside each file more than one mod changes, the one that wins in front.
- **The test**: 24 px, then motion off.

In stages:
- **32a, first drawings of each subject** (below, done);
- **32b, the picks made**: each picture at its size, exported at 1x and 2x by `export_all.py` (below, done);
- **32c, the test**: each read at its size in every look and a custom look, at 100, 150 and 200%, and History's
  undo with motion off (below, done).

**32a, done (2026-12-08)**, previewed on the private *Pass 32 The Other Pages* page: each picture at 48, 32 and 24 px,
then today's Fixes, Saves, History, Settings, *Arrange* and the files more than one mod changes, with the pictures in,
tinted live by the look, at 100, 150 and 200%.
- **Five new pictures**, in the set's oak, iron, linen, parchment, wax and stone, each a whole small scene like
  Pass 27's:
  - *the 4 GB patch*: an oak chest, iron-bound, its domed lid thrown back and nothing inside: room for more;
  - *DXVK*: a stone bridge over one arch: it carries the game's drawing across to Vulkan;
  - *a backup*: a scroll of parchment, tied with a cord and sealed in wax;
  - *Arrange*: three pennants on an oak rail between iron finials, the middle one lifted off to be rehung;
  - *a file more than one mod changes*: two banners crossed on their poles, the one that wins in front.
- **Two reused**: History's entries carry the barred door (the *applied* mark, small), and *Undo to here* plays its
  `-undo` clip, the bar lifting (Pass 25). Each look in Settings shows its own backdrop's three layers (Pass 26) in a
  small window, at ADR-0058's colours and strengths; Korcari has no backdrop, so its window is plain.
- **Made by** *rig_pictures.py* in `marks.blend`: a sixth starter, *Pictures*, beside Places at x 11, with
  *rig_places.py*'s own helpers. Like Places it has no body. The study renders and masks were made outside the kit;
  32b adds Pictures to *render_all_marks.py* and *export_all.py*.
- **Korcari** shows the pictures flat, as every mark: the bridge, the scroll and the banners keep their shape, the
  chest becomes a block, so 32b draws Korcari's as lines, as Pass 31 did.
- **The owner's answers** (2026-12-08): the two fixes' pictures go; the fixes stay words alone. The scroll, the
  barred door, the pennants, the crossed banners and the looks' pictures stay as drawn.

**32b, done (2026-12-08)**, on the same page.
- **Three pictures, each at the size its page shows it**: the scroll beside each backup (24 px), the crossed banners
  beside each "<mod> wins" (24) and the pennants beside *Arrange* (48). `export_pictures.py`, beside `export_all.py`
  like the crest's and the frames', writes `picture-<name>@<size>.png` and `@2x`, shaded against the plain shield as
  the places are: 1 to 5 KB each, 15 KB in all. *render_all_marks.py* renders the Pictures starter with the others.
- **Quiet, and none in Korcari**, as the owner had the empty places: tinted `TextSecondary` so they sit back behind
  the words, and Korcari shows the words alone (ADR-0052 §6: no ornaments but the headline marks). History's barred
  door follows them.
- **Within budget**: *audit_build.py* holds Pictures to 4,000 triangles, as a mark up to 48 px. The first build was
  12,380: the cord loops on the rail used Blender's default 12 steps a span (2,112 triangles each, for 2 px at 48),
  and the scroll's rolled edges, too small to see at 24, cost 6,000. Coarser loops and no rolled edges: the rail is
  now 3,140.
- **A fault found on the way**: since Pass 29a, `frames.blend` linked `materials.blend` and `rig.blend` by an absolute
  path into the Pass 29 worktree, so the kit rendered with Pass 29's `materials.blend`, without Pass 30's iron grain
  fix, and a fresh clone would have rendered it with no materials at all. Both now point at their siblings. Rendered
  again, only the eight iron pieces the fix touches change (0.8% on average at most), so 30c's and 31c's results
  hold. Every other mask of the 724 is byte for byte the same.

**32c, done (2026-12-08)**, on the same page. Each picture at its size on a card, in every look and a custom one, at
100, 150 and 200%, opened in Edge, photographed and measured as 31c was, its own flat silhouette as the stencil.
- **Each reads**: along at least 92% of its silhouette, a pixel at 3:1 against the card within a pixel's reach (the
  scroll, custom look, 100%, is the lowest); the bar was 90%. The barred door, drawn small: 95%.
- **Told apart**: the scroll, the crossed banners and the barred door share at most 0.38 of their ink. No red.
- **Korcari** shows none of them. **Motion off**: *Undo to here* plays no clip and the door stays still; with motion
  on, the bar lifts.
- **To reach the window**, each needs its own roadmap task, as the places do: the barred door's undo also wants a
  24 px clip, as the only one today is 64 px (the page shrinks it).

**Pass 32 is done.**

## Pass 33: The familiar (after 1.0)
**Set aside until after 1.0 (the owner, 2026-12-09)**: she wants the companions to have more charm and a cuter look,
which is more time than she wants to give them now. The ferret made so far is kept in #305; nothing in 1.0 waits for
it, since the guide has its own drawings (ADR-0051 §4). It's P2.12-12 to P2.12-14 in the roadmap.
- **Three candidates for the owner**, all our own and none from Thedas (ADR-0026 §5), from a ferret, a lantern-moth, a
  raven, a hedge-fox, sheep, or other animals like Dragon Age's (the owner's list, 2026-12-08).
- **For the one she picks**: at rest, speaking, pointing and asleep, each a still with a clip within ADR-0057's budget,
  about 64 and 96 px.
- **The test**: it's never louder than the guide's words, and its idle counts as the one loop on screen.
- **Out of it**: an ADR, *The familiar*, amending ADR-0051 §1 and §4 (the guide's drawings rendered, not vector).
- **Shows**: the cozy guide's card and the first run.

### 33a: three candidates (done 2026-12-08)
- **A seventh starter, *Familiars***, at x 13.2 in `marks.blend`, made by *rig_familiars.py* with *rig_places.py*'s
  helpers. Each candidate is drawn at rest, alive.
  - **A ferret** sitting up, its tail curled round its feet, a dark mask across its eyes, its head turned toward you.
  - **A raven** on a branch, its wings folded and its heavy beak toward you.
  - **A lantern-moth** seen from above with its wings open. Its body is lit from inside like a horn lantern (turned
    low), and each forewing has a small lantern for an eyespot.
- **Made as the set is**: the one light, smooth bodies drawn as a tube along a spine (`tube()`), with eggs of fur or
  feathers (`blob()`) for the head, legs and wings. The fur, the feathers and the eyes are the familiar's own surfaces
  (copies of the wool and the wax with their own lightness, ADR-0056 rule 2).
- **The private page** shows each at 96 px (the first run) and 64 px (the guide's card), in every look and a custom
  one, at 100, 150 and 200%. It's tinted quiet by default, with a switch for the heading's colour. Korcari shows the
  words alone (ADR-0052 §6).
- **Owner's answer (2026-12-08)**: alive only. 33a also carved each in oak, as the maker of the marks would whittle
  it, and she saw no reason for it, so it's gone.
- **Owner's answers (2026-12-08)**: the ferret, tinted with the heading's colour, so it reads as the guide's own
  voice.

### 33b: the ferret's poses and clips (done 2026-12-08)
- **Four poses, each a mark of *Familiars*** (the raven and the lantern-moth are gone from the rig):
  - *at rest*: sitting up, its tail round its feet;
  - *speaking*: its chin up and its jaw dropped;
  - *pointing*: its near forepaw raised toward the words beside it, its head turned that way;
  - *asleep*: curled up on the ground, its tail's tip by its nose, its eyes shut.
- **A pose is a handful of numbers** in *rig_familiars.py*: where the spine runs, where the neck is, how far the head
  turns and nods, the jaw, the eyes, the ears, the legs. Every pose is the same ferret, vertex for vertex, drawn at one
  scale, so it never grows or shrinks between poses.
- **The clips** (ADR-0057) are shape keys made by *rig_familiar_clips.py*, each key the ferret drawn in another pose:
  - an *-arrive* clip for speaking, pointing and asleep, frames -36 to 0, from at rest to the pose's still. It runs
    along a curve through the pose halfway between the two, so a turning head stays a head. Speaking arrives in a
    second and then says two short words;
  - the *-idle* loop at rest, frames 200 to 296: two breaths and a blink in four seconds. It's the one loop on screen.
- **Where each shows** (the private page): pointing for *Find your game* and *Turn them on*, speaking for *Add mods*
  and the welcome card, at rest for *Play*, asleep once *You're set*.
- **The export**: *export_familiar.py* (beside *export_all.py*) writes `familiar-<pose>@64` and `@96` with their 2x,
  and the clips' strips, `familiar-<pose>@<size>-arrive` and `familiar-at-rest@<size>-idle`. Every clip passes the
  export's checks. The biggest 2x strip is 212 KB (the idle at 96), under ADR-0057's 400 KB. Together they come to
  about 0.5 MB at 64 and 0.9 MB at 96.
- **The audit** holds *Familiars* to 12,000 triangles, as it does the Hall and the places. The heaviest pose (at rest)
  is 5,948.
- **Tinted** with the heading's colour; **Korcari** shows the words alone; **motion off** shows each pose's still.
- **For the owner**: do the poses fit their moments; clips at 96 px too, or the first run's stills only; anything about
  the ferret itself.
- **Owner's answers (2026-12-08)**: the poses fit their moments. Lying down needs a better motion, and the ferret must
  look much more like a ferret (she has photos and videos to share if they help).

### 33b again: a truer ferret, and lying down (done 2026-12-08)
- **Redrawn from a ferret's build**: a long, even body on short legs, a long neck, a small flat wedge of a head with
  low round ears, a tail half as long as its body. A sable's colours, three surfaces of its own (ADR-0056 rule 2): a
  dark mask across its eyes, dark legs and tail, a pale muzzle, cheeks and ears. At rest it sits up on its haunches
  with its forepaws dangling, as a ferret stands up to look round.
- **The poses are numbers in *familiar_poses.py*** (plain Python, like *weight.py*): where its hips are, which way its
  back sets off, how it pitches and bends, where its legs and tail go, how its head turns. *rig_familiars.py* draws
  them; every pose is the same ferret, vertex for vertex, and one scale fits every pose the clips pass through.
- **Lying down passes through real poses** (*LYING_DOWN*): leaning, down on all fours, lying in a C, two stages of
  curling, then asleep in a tight ball, seen a little from above, its face tucked in. A smooth curve through them
  (Catmull-Rom) carries the clip, so it never stops at one and never squashes between two. The head turns at most 75
  degrees from one pose to the next, so it never shrinks on the way.
- **It still takes 1.5 seconds** (ADR-0057 §1). The private page also has a 2.5-second cut to compare; only the
  familiar's ADR could allow it.
- **Sizes**: the biggest 2x strip is 159 KB (lying down at 96), the idle at 96 is 157 KB. The audit's heaviest pose is
  at rest, 6,688 of 12,000 triangles.
- **Found on the way**: *render_clips.py* leaves an older, longer render's frames in `renders/clips`, and the export
  counts them. Shortening a clip needs its old frames deleted first.
- **For the owner**: lying down in 1.5 or 2.5 seconds; clips at 96 px too; closer to a ferret now (if not, a few of
  her photos: side-on, sitting up, curled asleep, its face).
- **Owner's answers (2026-12-08)**: lying down keeps 1.5 seconds. It still looks a little weird, with no character
  or personality, and nothing cute about it. She shared photos of her own ferrets to draw from. They're kept off the
  repo and off every page.

### 33b from her photos: a face and a personality (done 2026-12-08)
- **Its face, as her ferrets look at the camera**: a round head a little big for its neck; big dark eyes, each with
  a light caught in it (a pale dot that shrinks away as the eyes shut); the mask a band across them; wide pale cheeks;
  a short, narrower muzzle and a small dark nose. Its ears are small, round and set wide, each with a darker inside.
- **A softer body**: fuller, with a bushier tail and a pale throat and chest (`bib()`).
- **A personality**: at rest it cocks its head at you (*roll*, a new number in `pose()`) and turns three-quarters
  toward you. The idle loop gains a *Head cocked* key: once each loop it tips its head the other way and back.
  Speaking cocks it the other way.
- **Asleep as hers sleep**: a ball, its neck laid over its own back (*pillow*), its head on its side on top, eyes shut
  in the mask.
- **Sizes**: the biggest 2x strip is the idle at 96, 228 KB of 400. The heaviest pose is at rest, 7,456 of 12,000
  triangles.
- **For the owner**: does it have some character now; cuter (toward a soft toy) or truer to life; clips at 96 px too.
- **Owner's answers (2026-12-08)**: it's cute now. Add realistic features (fur, eyes), and curl inward instead of off
  to the left: ferrets are bendy, but the lie-down looked off.

### 33b: fur, eyes, and curling in (done 2026-12-08)
- **Fur**: the coat's surfaces keep wool's grain, made fine clumps pinned to the body (its *Generated* coordinates,
  from before any clip's key, so the fur never slides as it moves), with a velvet sheen so its edges are soft.
- **Eyes**: smooth and wet under a clear coat, the caught light smaller. **Whiskers**, three a side (`whiskers()`),
  thin enough to be only a hint at 64 px.
- **Lying down curls in place**: its nose dips to the floor in front of it, it turns round on the spot, and it winds
  inward into a ball, its head resting on top in the middle and its tail wrapped round the outside. Two new numbers
  in `pose()`: *spiral* (the curl tightens toward its end, so the head winds into the middle) and a floor no point
  goes below. Its curl's middle is where it sat.
- **Sizes**: the biggest 2x strip is the idle at 96, 256 KB of 400; the heaviest pose is at rest, 7,744 of 12,000
  triangles.
- **For the owner**: does the curl look right now; fur and eyes enough, or soft tufts on the outline; clips at 96 px.
- **Her answer (2026-12-09)**: the curl still looks off.

### 33b: lying down, a pose on every frame (done 2026-12-09)
- **Why it looked off**: the clip blended six poses, and between two of them every point moved in a straight line.
  A body turning round cut across its own curl and shrank on the way, then sat nearly still for the last nine frames.
  It also curled away from you, so for most of the turn it was a log with its head hidden behind it.
- **Now**: lying down is drawn afresh on each of its 19 frames, from tracks in *familiar_poses.py*'s *CURL*, one per
  part with its own timing. Its front drops and its nose dips to the floor; then its front stays put and its back end
  swings round behind it, toward you, so its face stays in sight the whole way and its head hardly turns. Its hind
  legs fold late, its tail stays wrapped, and it winds a little past its curl and settles back with a sigh, its eyes
  closing slowly at the end.
- **Asleep, flipped**: the same ball as before, seen from the other side (so it curls toward you), and curled where
  it sat. At rest, speaking and pointing are unchanged, but every pose's body and tail now have rounded ends, where
  they had flat ones that showed as its hips swung round.
- **Sizes**: marks.blend grows by about 570 KB (a shape for each frame).
- **Her answer (2026-12-09)**: lying down looks right now; on to 33c.

### 33c: on the guide's card, in every look (done 2026-12-09)
Each pose's still at 64 and 96 px on the card's surface, in every look and a custom one, at 100, 150 and 200%, opened
in Edge, photographed and measured as 32c was, its own flat silhouette as the stencil.
- **Never louder than the words**: at most 0.8% of it is brighter against the card than the card's text, and its
  brightest twentieth stays below the text's contrast in every look (9.4 to the text's 13.3 in *Witch of the Wilds*).
- **Motion off**: with Windows' reduced motion, the guide's card and the first run show stills and nothing plays. With
  motion on, one clip plays at a time: the guide's ferret, breathing at *Play*. **Korcari** shows the words alone.
- **Told apart**: asleep shares at most 0.12 of its ink at 64 px with any other pose; the three sitting poses share
  0.65 to 0.85, as they're one ferret sitting up, told apart by its head and forepaw.
- **It doesn't read at 3:1 as the pictures do**: only 58 to 82% of it reaches 3:1 against the card within a pixel
  (the bar was 90%), and 46% of its outline. Its dark points (tail, legs, the mask) and the side the one light leaves
  in shadow sink into the dark card; at 64 px its tail and back legs almost vanish. Under hard light, any grey below
  about 0.29 falls under 3:1 on every look's card.
- **Ways it could read**, rendered in a scratch copy and tinted as the page does (the browser's numbers for today's
  ferret match within a point). The share reaching 3:1 across every look and size, its lowest in brackets:
  - as it is: 66% (57%);
  - the points as light as 0.35 (today 0.16): 78% (69%), but its face loses the dark mask;
  - a floor on the export's shadows (greys below 0.5 lifted to start at 0.33): flat and washed out;
  - lighter legs and tail (0.4), the mask kept dark: 78% (70%);
  - a rim of light, a second sun grazing it from behind, opposite the key light, at 4: 81% (72%);
  - lighter legs and tail and the rim: 93% (87%), and 89% of its outline. None is louder than the words.
- **For the owner**: which way on a dark card (as it is, lighter legs and tail, or those and a rim of light; the rim
  breaks the set's one light, so the familiar's ADR would say why); fur and eyes enough, or soft tufts on the outline;
  clips at 96 px.
- **Out of it**: [ADR-0064](../../docs/adr/0064-the-familiar.md), *The familiar*, Proposed. It takes her pick before
  it's accepted.
- **Her answer (2026-12-09)**: just the lighter legs and tail. Nothing said on tufts or clips at 96 px, so the fur
  and eyes stay as they are and the first run keeps its clips.

### 33c, applied: lighter legs and tail (done 2026-12-09)
- `rig_familiars.py` gives the familiar a fourth fur, *Fur grey, legs and tail (the familiar)* at 0.4, on the legs,
  feet and tail of *Its mask, legs and tail*. The mask and nose stay at 0.16 (*Fur grey, dark (the familiar's
  mask)*), so its face keeps the sable's mask. Still one light. Installed in `marks.blend`, the stills and clips
  rendered again.
- **Measured again in Edge**, every look, size and scale: 71 to 88% of it reads at 3:1 (it was 58 to 82%), 80% on
  average, and 69% of its outline (it was 46%). Still at most 0.8% brighter than the words; poses told apart as
  before.
- **Sizes**: the guide card's art at 64 px is 539 KB with its 2x, and the first run's at 96 px adds 1,088 KB. The
  biggest strip, the 2x idle at 96 px, is 290 KB of 400.
- [ADR-0064](../../docs/adr/0064-the-familiar.md) says so.
- **Her answer (2026-12-09)**: come back to the companions after 1.0, with more charm and a cuter look. ADR-0064 stays
  Proposed. To pick it up again, start from this branch's `marks.blend`: its *familiar_poses.py*, *rig_familiars.py*
  and *rig_familiar_clips.py* texts are the ferret's only source.

## Pass 34: Sound studies
- **About eight cues**: a mod turned on, a page turned, a wick catching, the door bar dropped, the bar lifted, *Play*.
- Each under 400 ms, all at one loudness, our own recordings or CC0, under 30 KB each.
- **A private listening page only**: nothing goes to the App.
- **Out of it**: the *Sound* ADR (ADR-0057 §8), shared with the music player's choice of audio library (P3-05).

## Before it ships (Passes 35 and 36)
Once the kit and the emblems exist: measure the whole set, then write its rules down.

## Pass 35: The whole set, measured
- **Size**: every mask, strip, emblem and cue against ADR-0052's and ADR-0057's budgets, the total in the App, and the
  memory once decoded.
- **At real scale**: the App's screens with `RealScaleLibrary` (`docs/REVIEWING.md` pass 6), in every look, at 100%,
  150% and 200% display scaling.
- **Every piece read again** at 24 px (the kit and the emblems at 16 px) and squinted at.
- **Every clip with motion off**: Windows' *Animation effects* off, *Motion: Off*, Korcari, and the window in the
  background each show the still.

## Pass 36: The art guide
The rules the passes found, on one page (`art/blender/ART-GUIDE.md`), so a new contributor makes a piece that belongs:
- the one light, the three drawings and when each shows, field and charge, *light means good*, the nail and strap sizes,
  how real things were made;
- the motion rules, a clip's property and its rest value;
- the window kit's rules (corners, repeating edges, the states), and the emblems';
- how to add a piece: from a starter, through the export, to a sheet in every look.

## Ideas for 1.0 (Passes 25 to 34 take them)
Ways to make modding feel like part of the game, each tied to a moment in the app. All our own art, all calm. Taken:
the setup hall, Sealed (as a barred door) and Play by Pass 25; the backdrops by Pass 26; empty places by Pass 27 (a
bookcase, two keys in two locks, a ledger and a compass); your crest by Pass 28; banners in a row and crossed banners
by Pass 32; the familiar by Pass 33 (after 1.0); sound by Pass 34.

- **The setup hall**: on the first run, a wall of unlit lanterns; each lights as a check passes (game found, documents
  found, backups ready). Progress you can see without reading.
- **Sealed**: while changes are applied, wax warms; when they're done, a seal is stamped (*Sealed*). Undo cracks it.
- **Banners in a row**: add-ins' priority shown as banners hung on a rail, reordered by rehanging them.
- **Where mods overlap**: two crossed banners, the one that wins in front.
- **Empty places with a picture**: an empty rack (*Nothing here yet*), two banners hanging side by side (*Nothing
  overlaps*).
- **A backdrop for each look** behind the header: our own painted silhouettes with slow drift (mist at a forest edge
  for Witch of the Wilds, embers for Blood and Shadow, wisps for The Fade; none for Korcari).
- **Play**: the doors swing open across the window, then the game starts.
- **Your crest** (below), with the headline marks hanging on it, and perhaps a small familiar of our own making that
  speaks the cozy guide's lines (ADR-0051).
- **Sound, off unless you turn it on**: a clink when a mod turns on, a page turning, a wick catching.


## Your crest (an idea for later)
Every profile could have a crest of its own in a corner of the window, next to the profile's name: a small companion
that's yours to make.

- **It's built from parts**: a shield shape (heater, round, kite, banner), a division (per pale, per bend, quarterly,
  chevron and so on), a charge (lantern, key, hammer, oak leaf, our own drawings), and a motto line you type. Colours
  come from the theme's tokens, so every crest reads in every theme.
- **It's yours from the first second**: a crest is made from the profile's name the moment a profile exists (the same
  way the mock gives a mod without a picture a crest), with *Make it mine* to change any part, or *Try another*.
- **It keeps you company**: the readiness marks from Pass 1 hang *on your crest* instead of on a stranger's shield. The
  lantern lights when the game is ready, a ! tag hangs on it when something needs a look, and the door opens on your
  first visit. This turns the shield you found bland into your own shield.
- **It stays calm**: no points, no streaks, nothing that nags. Maybe one quiet keepsake (a sprig of laurel after the
  first launch that works), and only if that feels right to you.

This is a new feature, so it needs an ADR (it extends ADR-0017's look per profile, and ADR-0026's art rules) and a
place on the roadmap before any app code. The art side is a parts kit: four shield shapes, about eight charges and the
state badges from Blender, and the divisions as simple vector shapes.
