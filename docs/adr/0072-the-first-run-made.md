# ADR-0072: The first run, made

- **Status:** Proposed
- **Date:** 2026-12-19
- **Builds on:** [ADR-0066](0066-the-window-made.md) §7 (the first run) and §9 (what every page keeps to),
  [ADR-0051](0051-the-cozy-guide.md) as §7 amends it, and [ADR-0057](0057-motion.md) (motion)

## Context
Mock pass M8 ([MOCK-PASSES.md](../MOCK-PASSES.md)) drew the first run as one card at a time: *Welcome*, the Hall whose
lanterns light as each check passes, the compass when no game is found, then the guide, each step's picture the thing
itself. ADR-0066 §7 settled that much. Building it in the App (P2.11-13) needs a few answers the mock didn't have to
give, as the mock's game is made up and the App's is real:
- what makes the first profile, which the App needs before it can look for a game;
- what the Hall's three lanterns stand for, as the App checks a game in one go, and doesn't check room for backups;
- where the guide's bookcase gets its crests, and what its switches turn on.

## Decision
1. **Welcome** is Home's card while there is no profile, in place of the headline and the guide. *Find your game*
   opens *New profile…*'s sheet (ADR-0066 §1), which looks for the game as it always has. The four looks are tiles,
   as in Settings › *Look*, and pressing one changes the window at once.
2. **The Hall** follows the first profile, made from *Welcome*'s *Find your game*, until *Start the guide* is
   pressed. Its three lanterns are the first check of the game, read in three parts:
   - *Your game*: the game's folder and its program were found;
   - *Your saves and mods*: the documents folder was found;
   - *Nothing in the way*: nothing else stops the game. (The mock's *Room for backups* isn't something DAORework
     checks, so it isn't said.)

   They light one after another, 1.2 seconds apart, once the check is in; at once with motion off or in *Korcari*,
   which the window decides as it does for *Play*'s moment (ADR-0066 §2). All three lit says *All set*, with *Start
   the guide*. One that doesn't light says *Not ready yet* and *See what's wrong*, and the Hall lights the rest when a
   later check passes.
3. **No game found yet** is the Hall when its first lantern can't light: the compass, how to find the folder in
   Steam, *Choose the folder* (Settings › *Game folders*) and *Look again*, which looks on every drive again and uses
   the first copy found.
4. **The guide** opens at the first step not done, so after the Hall that's *Add mods*. It stays on the step shown
   until the player moves it: a lantern goes to its step, and *Next* (*Not now* while the step isn't done) to the next.
   - *Add mods*: the empty bookcase. Files dropped on it are added as on Mods, and *Add mods* opens that sheet.
   - The bookcase and *Turn them on* show the first three mods in the Library, each as its kind's crest. *Turn them
     on* gives each its switch, which shows its preview as on Mods, and a crest lifts once as its mod turns on.
   - *Play*: the doors, shut. Pressing them, or *Play*, starts the game, and *Play*'s moment opens them over the window
     (ADR-0066 §2). The guide is finished as ADR-0051 §3 says.
5. **Stills** where motion is off and in *Korcari* (ADR-0057 §3). A picture with no bare mark, such as the bookcase
   or the compass, isn't drawn in *Korcari* (ADR-0052 §6); on *Welcome* and *No game found yet* the words close up.
6. ***Play* waits** while *Welcome* or *No game found yet* shows, and in the Hall until its first lantern is lit.

## Consequences
- A player names their first profile, as every profile is named today. Naming it for them is a choice for the owner.
- The Hall reads the check the window already runs, so it adds no check of its own and can't disagree with
  Troubleshooting.
- A player with many mods sees three on the bookcase; the rest are on Mods.
- The guide's vector drawings (`GuideFind`, `GuideAdd`, `GuideSwitch`, `GuidePlay`) go, as ADR-0066 §7 said.

## Alternatives considered
- **Make the first profile without asking its name:** quicker, but every other profile is named, and a name chosen
  for the player is one more thing to find and change.
- **A check for each lantern:** three checks where one does, and slower for no more truth.
- **The guide always on its first step not done:** a step done on the card would jump away before *Next* was seen.
