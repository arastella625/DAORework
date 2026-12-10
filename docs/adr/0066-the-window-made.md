# ADR-0066: The window, made

- **Status:** Accepted (by the owner, 2026-12-09)
- **Date:** 2026-12-09
- **Amends:**
  - [ADR-0026](0026-workflow-first-layout.md) §1 (the header, *Arrange*, Fixes, History and Settings), §2 (what comes
    after 1.0 has a place) and §6 (the order it's built in). Its §4 and §5 are amended by
    [the window kit's](0059-the-window-kit.md).
  - [ADR-0050](0050-a-calmer-window.md) §1 (one more headline) and §3 (a mod opens as a sheet)
  - [ADR-0038](0038-rows-a-sheet-and-drag.md) (the preview is in the window's middle)
  - [ADR-0034](0034-picking-up-new-downloads.md) §5 (*New downloads* on Mods is the *Add mods* sheet)
  - [ADR-0042](0042-finding-the-problem-mod.md) (*Find the problem mod* is on Fixes)
  - [ADR-0017](0017-custom-looks.md) (a profile's look is chosen in Settings)
  - [ADR-0051](0051-the-cozy-guide.md) §1 (a step is done on the card itself), §2 (*Find your game* is done before the
    guide starts) and §4 (the guide's pictures are our finished art)
  - [ADR-0057](0057-motion.md) §1 (*Play*'s moment is longer)

## Context
Our own art was made a piece at a time, and nothing said how the whole window looks with it. Eleven mock passes
([MOCK-PASSES.md](../MOCK-PASSES.md), M0 to M10) drew every page, sheet and state from the real art, and the owner
chose between real pictures. This records where those choices differ from what was decided before. Whatever isn't named
here stays as it is: six tabs, plain words, a preview before every change, *Undo* for each.

The mock (`art/mock/`) is the picture to build from. Where it and an ADR differ, the ADR wins.

## Decision
1. **The header** is 104 tall, with the look's backdrop behind it: the profile on the left, *Play* on the right.
   *New profile…* is the profile menu's last entry, opening a small sheet, as ADR-0026 §1 already said. The tabs under
   it have an emblem and a word each.
2. **Home.**
   - The headline's mark is 96, with its clips and loops; *Welcome*'s is 128. All of them keep to ADR-0057 §6's 400 KB.
   - Pressing *Play* fills the window for 2.6 seconds, as the doors swing open. A click or any key skips it. With
     motion off, or in *Korcari*, there's a card instead.
   - A sixth headline, *A change stopped*, when a change didn't finish. It's the one headline with two buttons, *Finish
     it* and *Put it back*, as neither is right for everyone. No other change can start until one is pressed.
   - While a change is made, once it's done and as the game starts, the card says so for that moment, its doors shut,
     barred or flung open.
   - *Last change* shows the mod's own picture or crest.
3. **Mods.**
   - A mod opens as a sheet down the window's right side, with the list still beside it, and *Previous* and *Next*.
   - *Arrange* is a list with each mod's picture, not banners on a rail. It shows only mods that share files, the rest
     a click away.
   - *Add mods* is one sheet, reached from Home and Mods: each new download, ticked, and what happens where the player
     already has it (ADR-0039).
   - Moving from Vortex (ADR-0028 §3) is a card at the top of Mods, shown until its three steps are done.
   - *Find the problem mod*, and what's new since the game last worked, move to Fixes, as *When something goes wrong*.
   - *Turn off selected* joins *Turn on selected*.
4. **Every sheet** that asks something is in the window's middle, and nothing under it can be used until it's answered.
   One taller than the window scrolls, and a long list inside *Details* scrolls by itself, so the buttons can always
   be reached. *Arrange* keeps its own bar, as a move needs the list.
5. **History is one list**, for mods, fixes and saves, newest first by day, with *Show* for one kind. Each kind
   still undoes apart: undoing a mod leaves a later fix alone. *Undo to here* names every change that goes with it.
6. **Settings shows one part at a time**, chosen down its side: *Look*, *This window*, *New downloads*, *Game folders*,
   *Troubleshooting*. A profile's own look, and what's behind the header (ADR-0065), are chosen under *Look*. A custom
   look saves as it's changed.
7. **The first run** is one card at a time: *Welcome*, which offers the four looks; the Hall, whose lanterns light as
   each check passes; then the guide, starting at *Add mods*. The guide's pictures are the thing itself, done by hand:
   downloads dragged onto a bookcase, crests lifted by their switches, doors that open on *Play*. Each can be done by
   a button and from the keyboard too.
8. **After 1.0 has its places**, all inside the six tabs: the crest beside the profile; saved sets and *Try it on* at
   the top of Mods; music in the header and *This window*; Nexus's downloads under *Worth a look*; *Look inside* under
   *Details*; the companions in the guide. Nothing in 1.0 hints at them or leaves a hole for them.
9. **What every page keeps to**, in every look: 4.5:1 for words and 3:1 for controls; a name on every control; Tab
   goes down the page in order; anything pressed is at least 24 by 24; all of it can be reached at 720 by 480, the
   window's least size. With motion off, only the progress band moves.
10. **Built in Phase 2.11's steps** ([ROADMAP.md](../ROADMAP.md)), each its own PR with screenshots beside the mock's.

## Consequences
- Every page changes, so the README, the website and the Nexus page get new screenshots once, at the end.
- A mod's sheet is 520 wide, so it covers most of the list at the window's smallest width.
- History needs one order over two kinds of record (mods and fixes), kept apart on disk today. Saves joins them.
- *Putting saves back* (P2.11-17) and *See what it adds* (P2.11-16) come into 1.0. The first needs its own ADR, as the
  saves folder is only ever read today.
- All the window's art, at 100% and 200%, comes to about 6.5 MB in the App (Art Pass 35).

## Alternatives considered
- **Keep the window, only put the art in it**: the art was sized for places that no longer fit it (a 57-tall header, a
  64 mark), and the pages it exposed as long or split (Settings, History) would stay so.
- **A seventh tab for what comes after 1.0**: the mock fitted it all without one (M9).
- **A mod's page in place of the list** (ADR-0050 §3): going through 70 mods meant going back 70 times.
- **The preview docked under the list** (ADR-0038): it squeezed the list, which can't be used while it's up anyway.
- **No moment for *Play***: the owner wants 1.0 to feel like part of the game, and one key skips it.
