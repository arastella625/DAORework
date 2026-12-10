# Mock passes: the whole window, drawn from our own art

**Status:** for the owner to read. Nothing here is built. The passes end in an ADR, *The window, made*, that amends
[ADR-0026](adr/0026-workflow-first-layout.md) and [ADR-0050](adr/0050-a-calmer-window.md); no App code changes before
it and a roadmap task (Phase 2.11 in [ROADMAP.md](ROADMAP.md)).

**Why:** every piece of art so far ([`art/blender/ART-PASSES.md`](../art/blender/ART-PASSES.md)) was checked on its own
page. The clickable mock stopped at the 0.8 marks, and its Fixes, Saves, History and Settings are placeholders. These
passes draw the whole window, tab by tab, from the finished pieces and the window kit (Art Passes 29 to 34), so the
owner decides how it looks before it's built.

**How each pass works**, as the art passes do: one private mock page, at most three questions for the owner, and a
**Done (date)** record with her answers. Each pass shows every look (Korcari flat), *Motion* on and off, and 100%,
150% and 200% scaling.

## M0: The bench
- The mock's source moves into the repository, `art/mock/` (its README says how to build it); the page it builds,
  with the masks inside, stays out, as `export/` does.
- Split by tab, so each pass changes one part.
- It draws the real exports: masks, clip and loop strips, the backdrop's layers, the Hall, the moments and the empty
  places, all tinted by one hard-light function, the App's way (ADR-0052 §3).
- Switches for the look, *Motion*, the display scaling and a library of 70 mods (`RealScaleLibrary`'s shape).

**Done (2026-12-09)**, on the private *DAORework Window Mock* page. The owner: looking great so far, and three things
to change, drawn in the mock the same day (M1 and M8 have what they settle).
- **Split by tab** (`art/mock/src/`), no part over 150 lines. It reads the looks' colours from the app's themes as
  it's built, so it can't drift from them.
- **Real art**: the eight headline marks with their clips and the two flames' loops, the Hall, the empty places, each
  look's backdrop drifting, the crests and roundels. The window kit's frames are on every card, sheet and the header
  (ADR-0059), as every tab shares them; its controls, and the tabs' emblems, wait for M1.
- **ADR-0057 and ADR-0058 as written**: a clip plays when the headline changes, not each time Home shows; one loop at
  a time, so the backdrop holds still while a flame burns; *Motion: Off* and Korcari draw stills. Checked in a browser
  in every look and a custom one, with a few mods, 70 and none, at 100 and 200%, and on a phone's width.

## M1: The shell
- The header: the profile, a place for the crest, *New*, *Create*, *Play*; the backdrop behind it (ADR-0058).
- The six tabs with their emblems (Art Pass 31), the footer's promise, the change banner, the kit's frames.
- **Your own header** (the owner, 2026-12-09: people could make the header's animation in Aseprite and upload it, in
  1.0; the owner will draw one another night). [ADR-0065](adr/0065-your-own-header.md), Proposed.
  Drawn in the mock, under Settings › *Header*: *The look's own*, *Your own* or *Nothing*.
  - It takes the `.aseprite` file itself, so nothing needs exporting, or a GIF or PNG; up to 64 pixels tall, drawn
    larger by whole numbers so pixels stay square. *Start from ours* gives a file to paint over
    (`art/mock/starter/`).
  - A layer named *far*, *near* or *air* drifts and repeats at ADR-0058's pace; any other stays in the middle. Frames
    play at the file's own timing.
  - Its colours are its own, or the look's (ADR-0052 §3's hard light over the picture's greys).
  - ADR-0058's rules hold: still with motion off or another clip playing, none in Korcari. Where its §5 dims the whole
    band for a look's backdrop, this fades only behind the words, so the rest shows as painted.
- **Settles**: emblems and words, or words only? The header's height? Where the crest and the music control sit?

**Done (2026-12-09)**, on the same page:
- **The kit's controls in every tab** (ADR-0059 §6 and §7): buttons, fields and dropdowns, switches, check boxes and
  the open tab's marker, gilt, and iron on a sheet; they glow when pointed at and turn when pressed. Korcari keeps
  plain lines.
- **The tabs** with their emblems and words (the owner, 2026-12-09).
- **The header** at 104, taller than today's 57 or so, so the whole backdrop shows with sky above it, and a header of
  the player's own has room (the owner, 2026-12-09).
- **A new profile is the profile menu's last entry**, opening a small sheet, in place of *New*, its box and *Create*
  in the header: made once in a while, they take a third of a row seen every day.
- **The change banner** under the tabs, over every page, with the progress band; nothing else can be pressed until
  it's done.
- **After 1.0's places**: the profile's crest where the feather is, and the music control beside *Play*.

## M2: Home
- The seven headlines, each with its clip arriving and the flame's loop; the backdrop holding still while it burns.
- *Play*'s moment, *Last change · Undo*, *Worth a look*, and the guide's place.
- **Settles**: the clips' timing; can *Play*'s moment be skipped?

**Done (2026-12-09)**, on the same page:
- **Home's picture** at 96, not the app's 64 (the owner, 2026-12-09), so the export needs the headline's clips and
  loops at 96 too; the mock enlarges the 64's 2x strips.
- **Pressing *Play*** fills the window (the owner, 2026-12-09): the doors swing open as light spreads behind
  them, 2.6 seconds, and a click or any key skips it. With motion off, or in Korcari, it's always the card.
- ***Last change*** shows the mod's own picture or crest. *Undo* asks first, on the same sheet as any change, and then
  the bar lifts off the doors (the `-undo` clip).
- ***Worth a look*** has an icon a row (Art Pass 31). *Checking your game* takes History's hourglass and the progress
  band, in place of a drawing the mock had made up.
- The guide's place is the headline's card, as M0 drew it.

## M3: Mods
- *List | Cards*, *About this mod*, *Where mods overlap* (crossed banners), *Arrange* as banners on a rail, search and
  sort, the preview sheet, and the four pictures for empty places.
- Room for *Set ▾*, saved sets' switcher, after 1.0.
- Runs before P2.10-06 builds the calmer list, so it's built once.
- **Settles**: now that rows have pictures, do they still open in place, or as a sheet? *Arrange* as banners?

**Done (2026-12-09)**, on the same page:
- **A mod opens** as a sheet down the window's right, the list still beside it (the owner, 2026-12-09), not the page
  in place of the list ADR-0050 §3 has. *Previous* and *Next* go through the list, and closing it returns to the mod's
  place there.
- ***Arrange*** is a list, as today, each mod with its picture (the owner, 2026-12-09, over its banners on a rail). It
  drags, has arrows for the keyboard, and one preview covers every move. It shows only the mods that share files, as
  the rest can go in any order, and beneath them who wins each file, with the crossed banners (Art Pass 32).
- **The list**: rows or cards, with search, *Show* (all, on, off, needs a look) and sort. The message after turning
  several on is one line, and what needs a look is a click away (ADR-0050 §2).
- **The preview** shows the mod's picture, what character creation gains, and its options, which *Apply* waits for
  (ADR-0053 §5). It's in the window's middle, not docked under the list as ADR-0038 has it, since nothing under it can
  be used while it's up; *Arrange* has its own bar for a move.
- ***Where mods overlap*** says what to do about two mods that could break quests: turn one off. *Arrange* can't
  settle that one, as an add-in's order is its Priority.
- **The small icons** are Art Pass 31's, in place of the mock's stand-ins, and Korcari draws them as lines
  (ADR-0059 §9). What a mod adds is words alone.
- ***See what it adds*** comes in 1.0 (the owner, 2026-12-09; P2.11-16): who each hairstyle, face and colour is for, and
  its name. After 1.0, behind its switch: *Set*, for saved sets.
- **Fixed on the way**: in the taller header, the backdrop's far layer ended in a hard line under the sky; it fades
  out there now. The app needs the same (ADR-0058).

## M4: Fixes
- A card for each fix with its picture (Art Pass 32), what's on now, *Find the problem mod*, the last setup that worked.

**Done (2026-12-09)**, on the same page:
- **Two cards**, the 4 GB patch and DXVK, in words alone (Art Pass 32 left the two without pictures): what it does, and
  the switch, whose preview says what changes. DXVK has *Set up DXVK* until it's set up.
- **On a copy from Steam** the patch has a lock and *Can't be used* in place of its switch, and says why. A switch in
  the mock's bar, *The game is*, shows both.
- ***When something goes wrong*** holds *Find the problem mod* and what's new since the game last worked, with *Go
  back to those mods*.
- **The search** (ADR-0042) shows every mod it's testing as its picture: lit while it's still on, dark while it's off
  this round, and faint with a tick once it's ruled out. *Don't save while testing* stays in sight all the way.
  *Check with no mods first* is a tick on its first sheet. *Forget this search* isn't drawn: it shows only when going
  back can't be planned.

## M5: Saves
- Backups and restore, the ledger when there are none yet.

**Done (2026-12-09)**, on the same page:
- **How many saves aren't backed up** comes first, with *Back up now*. The kit's progress band runs while it copies,
  and the new backup arrives at the top of the list.
- **The list**: the sealed scroll (Art Pass 32), when, how many saves and how big, and *Keep the newest*.
- ***Restore*** comes in 1.0 (the owner, 2026-12-09; P2.11-17). The app only makes backups today, and its saves folder
  is only ever read. The mock's preview backs up today's saves first, and leaves newer ones where they are.

## M6: History
- Each change with its undo mark, *Undo* and *Undo to here*, the barred door lifted (the `-undo` clip).

**Done (2026-12-09)**, on the same page:
- **One list** (the owner, 2026-12-09), newest first and grouped by day, for mods, fixes and saves alike, with *Show*
  for only one of them. The app has two lists today. Each still undoes on its own: undoing a mod leaves a fix made
  since alone.
- **Pointing at *Undo to here*** lights every change that goes with it, and the preview names them.
- **The bars lift** off those changes' doors one after another, and then it's undone. Home's *Last change* is the top
  of this same list.

## M7: Settings
- The looks (the four, a custom look, its own picture), *Motion*, *Sound* (greyed until its ADR), the guide again,
  game folders, troubleshooting, new downloads.

**Done (2026-12-09)**, on the same page:
- **Its parts down the side** (the owner, 2026-12-09), one shown at a time: *Look*, *This window*, *New
  downloads*, *Game folders* and *Troubleshooting*. The app has one long page today.
- **Look**: each look by its own backdrop (Art Pass 32), which changes the window at once, and a look for one profile
  alone (ADR-0017), moved here from the profile's page. *Make your own* starts from the look that's on.
- **A look of your own**: its name, the look it starts from, its colour (a red is refused) and a picture behind the
  pages, which can't be veiled less than its words need (ADR-0017). It saves as you go, with no *Save* button. Then
  the *Header* card (ADR-0065).
- **This window**: *Motion* (ADR-0057) and the guide again. *Sound* and *Music* show only with *After 1.0*, as a
  greyed choice nobody can press is no help in 1.0.
- **Troubleshooting** says what's wrong first, then what's fine, with *Check again*; then *Find the problem mod*, the
  details to paste when asking for help, and one file for a bug report. Nothing is sent.

## M8: The first run
- The Welcome doors, the Hall's lanterns lighting as each check passes, the guide's four steps, the compass on
  the map when no game is found yet.
- **The guide, done by hand** (the owner, 2026-12-09: its icons look odd beside everything else, and it could be more
  interactive). ADR-0051 §4's vector drawings go; M10's ADR amends it. Drawn in the mock:
  - Each step's picture is our finished art, and the thing itself: the compass; the bookcase that downloads are
    dragged onto (or pressed), where their crests appear; those crests, lifting as their switches turn on (each with
    its preview); the doors that swing open on *Play*.
  - Four lanterns along the bottom, one a step. Each lights when its step is done, and pressing one goes to it.

**Done (2026-12-09)**, on the same page:
- **One card at a time**, its picture larger over its words: the open door, the Hall, the guide. *Play* waits until
  there's a game to play.
- **Welcome** also offers the four looks (the owner, 2026-12-09), and the window changes as one is pressed.
- **The Hall's lanterns** light by themselves as each check passes; then *Start the guide*.
- **The guide starts at *Add mods***, its first lantern lit, as the Hall found the game already (ADR-0051 §2). *Find
  your game* is still there to press.
- **No game found yet** has the compass, how to find the folder in Steam, and *Look again*.
- **Taking over mods already in the game** shows its preview first, like any other change.

## M9: Room for after 1.0
- The crest maker, saved sets, the companions, *Try it on* (a character built from the mods' hair and faces, P2.12-15
  to P2.12-17), the music control, Nexus *Mod Manager Download* links arriving, *Look
  inside*, and Linux's words; each marked *later*.
- **Settles**: each fits without a seventh tab.

**Done (2026-12-09)**, and it all fits (the owner's word): set *After 1.0* to *Shown*, and each has a dashed line
round it.
- **Your crest** takes the feather's place beside the profile, and pressing it opens the crest maker. A profile's name
  makes its first crest. The headline marks don't hang on it yet (P2.12-06).
- **Saved sets**: *Set* at the top of Mods says which set is on. Switching is one preview, one entry in History and
  one *Undo*. Saving, sharing and opening a set someone sent are in the same menu.
- **Music**: one button in the header, which plays and stops it; how loud and which folder are in Settings › *This
  window*, with *Sound*. Its button needs a small icon of our own.
- **Nexus's downloads** show on Home under *Worth a look* as they arrive. Settings › *New downloads* has the switch.
- **Try it on** opens from Mods, or from a mod that adds hair or faces, with that mod's choice picked. A mod that's off
  has *Turn it on* right there. The portrait is made up until its spike (P2.12-15).
- **Look inside** is under a mod's *Details*.
- **Linux** (the *Runs on* switch): its own folders, no DXVK, *Not scanned*, and *Motion* follows the desktop.
- **The companions** take the place of the guide's own drawings, so they need no room (P2.12-14).

## M10: The whole window
- **Not drawn yet**, so drawn here: moving from Vortex, mods arriving, a change that stopped part way, and a change too
  long for the sheet. (The *Combined files* card turned out to be M3's *Where mods overlap* already.)
- Real scale, every look, Korcari, motion off, the keyboard's order and contrast, all together.
- **Out of it**: the ADR *The window, made*, with M0 to M10's answers and their screenshots. Where an answer differs
  from an ADR, it amends that one too. So far: ADR-0058 §2's header height (104, M1); and from M2, ADR-0057 §1's 1.5
  seconds (*Play*'s moment is 2.6) and §6's 400 KB (a flame's loop at 96 will likely pass it); and from M3, ADR-0050
  §3's page (a sheet) and ADR-0038's docked preview (in the middle); from M7, ADR-0017's look for a
  profile (in Settings); and from M8, ADR-0051 §2's first step (done in the Hall).

**Done (2026-12-09)**, and the whole window is settled (the owner's word), on the same page:
- **Moving from Vortex** (ADR-0028 §3): Home says it's the one thing first, and its three steps are a card at the top
  of Mods, with a button on only the step you're at. *Purge* is the one step done in Vortex itself.
- **Adding mods** is one sheet, from Home or Mods: every new download ticked, what each one is (new, newer than one
  you have, or in your game already), and which to keep where there are two. They wait in the list, off.
- **Taking over mods already in the game** lists them, names the loose files, and has *Swap* where two change one thing.
- **A change that stopped part way** takes Home's headline: *Finish it* or *Put it back*. Until then, any other change
  asks the same.
- **A mod that runs inside the game** has its warning and *I trust this mod* in the preview, never ticked already
  (ADR-0033 §3). *Turn on selected* leaves such a mod out and says so, and on Linux it stays off.
- ***Turn off selected*** is beside *Turn on selected*. A long *Details* scrolls in the sheet.
- **Checked**: every page and sheet in all four looks, with a few mods, 70 and none. The lowest contrast for words is
  4.82:1 (the main buttons; 4.5 is the floor). Every control has a name, and Tab goes down each page in order. At 150%
  and 200%, at a phone's width and at 720 by 480 (the window's least size), nothing is out of reach. With motion off
  or in Korcari, only the progress band moves.
- **Found**: the mock's check boxes took presses over 20 px only, so they now take 32, as the app's do (24 in
  Korcari).
