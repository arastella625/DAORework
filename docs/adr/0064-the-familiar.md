# ADR-0064: The familiar

- **Status:** Proposed, and set aside until after 1.0 (the owner, 2026-12-09): she wants more charm and a cuter look
  first. Until it's accepted, ADR-0051 and ADR-0057 stand as they are.
- **Date:** 2026-12-09
- **Amends:** [ADR-0051](0051-the-cozy-guide.md) §1 and §4 (the guide's drawing is one familiar, a ferret, rendered
  in Blender as grey masks like the marks, not vector drawings) and [ADR-0057](0057-motion.md) §2 (the ferret's
  breathing at rest is a loop of something alive by nature)

## Context
ADR-0051 gave each step of the cozy guide "a drawing", made as vector drawings in the theme's colours. Since then
ADR-0052 made all of DAORework's art in Blender, as grey masks laid in hard light over a look's colour, and ADR-0057
let those pieces move. A vector drawing on the guide's card would be the one piece in the window drawn another way.

`art/blender/ART-PASSES.md` Pass 33 made a companion for the guide instead, on the private *Pass 33 The Familiar*
page. The owner picked a ferret from three candidates (33a), shaped it from photos of her own ferrets (33b), and its
test (33c) put it on the card in every look. Along the way it found:
- A pose blended from a few others moves every point in a straight line, so a body turning round shrinks and slides.
  Lying down is drawn as its own pose on each of its 19 frames.
- Tinted with the heading's colour, at most 0.8% of it is brighter against the card than the card's words, in every
  look and scale.
- Asleep shares at most 0.12 of its ink at 64 px with any other pose. The three sitting poses share 0.65 to 0.85:
  one ferret sitting up, told apart by its head and forepaw, and by the step's words.
- On a dark card it didn't read at 3:1 as the marks and pictures do: 58 to 82% of it did, where they reached 90%.
  Its dark tail and legs, and the side the set's one light leaves in shadow, sank into the card. Lighter legs and tail
  reach 78% and 69% of its outline (from 46%); a second, softer light from behind as well reaches 93%, but breaks the
  set's one light. The owner picked lighter legs and tail alone.

## Decision
1. **One familiar, a ferret,** is the guide's drawing (amends ADR-0051 §1). It's our own animal, from no game or mod
   (ADR-0026 §5), and the same ferret on every step and on the first run.
2. **Four poses, one for each kind of moment:**

   | Pose | When |
   |---|---|
   | *Pointing*: a forepaw raised toward the words | *Find your game*, *Turn them on* |
   | *Speaking*: its chin up | *Add mods*, the first run's *Welcome* |
   | *At rest*: sitting up, breathing | *Play* |
   | *Asleep*: curled up, its eyes shut | *You're set* |
3. **Drawn like the marks** (amends ADR-0051 §4): rendered in `art/blender/marks.blend` (*Familiars*) from
   `familiar_poses.py`, exported as grey masks with alpha, `familiar-<pose>@64` on the guide's card and `@96` on the
   first run, each with its 2x. It's tinted with the `Heading` token, as the guide's own voice, so every look and a
   custom one recolour it. *Korcari* shows the words alone (ADR-0052 §6).
4. **Motion, by ADR-0057's rules:**
   - Each pose but *at rest* has an `-arrive` clip from *at rest*, at most 1.5 seconds, played when the step changes
     and not each time Home is shown. *Asleep*'s is lying down.
   - *At rest* has one `-idle` loop, two breaths and a blink in four seconds (amends ADR-0057 §2: a breathing animal is
     alive by nature). It counts as the one loop on screen, so Home shows no other loop while the guide is at *Play*.
   - With motion off, in *Korcari*, or with the window in the background, each pose shows its still.
5. **Never louder than the words.** Less than 1% of the familiar is brighter against the card than the card's text;
   it's never bigger than 64 px on the card or 96 px on the first run, and it never stands in for the step's words: a
   screen reader hears the step, not the ferret. It isn't held to 3:1 as a mark is, since it carries no meaning the
   words don't. Its legs, feet and tail are a lighter grey (0.4) than its mask (0.16), so its outline reads on every
   look's card, and it keeps the set's one light (Pass 33c, the owner's pick).
6. **A budget.** *Familiars* stays under 12,000 triangles a pose in `audit_build.py`. Every clip keeps ADR-0057 §6's
   budget. The guide card's art is about 0.55 MB in the App at 64 px; the first run's clips at 96 px add about 1.1 MB,
   or the first run shows stills only.

## Consequences
- The guide has a face: one character greets the player and goes to sleep when they're set, instead of four unrelated
  drawings.
- P2.9-03's guide uses the same control that plays a strip and falls back to the still (ADR-0057), with no vector
  drawings to make.
- The familiar's art is reviewed like the marks: `ART-PASSES.md` records each change, and the export's checks (a clip
  ends on its still, strips divide into frames) cover it.
- Lying down's 19 frames are 19 shape keys in `marks.blend`, about 570 KB of it.
- No App code is written until a roadmap task takes this.

## Alternatives considered
- *Vector drawings, as ADR-0051 said:* the one piece in the window drawn differently, and none of the other art's light.
- *A raven or a lantern-moth* (33a's other candidates): the owner picked the ferret.
- *Carved in oak, as the marks' maker would whittle it:* the owner saw no reason for it (33a).
- *A rim of light from behind as well* (93% at 3:1): a second light only the familiar has, against ADR-0052's one
  light; the owner found lighter legs and tail enough (33c).
- *Its points as light as 0.35, the mask too:* its face loses the sable's dark mask (33c).
- *No familiar, the guide's words alone:* the cozy guide loses the warmth the owner asked for, and every look but
  Korcari already shows art.
