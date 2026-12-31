# ADR-0072: The first run, made

- **Status:** Accepted (by the owner, 2026-12-20)
- **Date:** 2026-12-19, amended 2026-12-28: the bookcase fills with books, and the first one is seen before the guide goes
  on (§4), on the owner's yes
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
1. **Welcome** is Home's card once the profile list has been read and holds none, in place of the headline and the
   guide, so a returning player never sees it flash by. *Find your game* makes the first profile itself, named
   *Default* as the mock's is, with no sheet, and it looks for the game as a new profile always has. Before the list
   is read, the headline's *Find your game* opens *New profile…*'s sheet (ADR-0066 §1), as the name might be taken.
   The header's own *New profile…* is hidden while *Welcome* shows. The four looks are tiles, as in Settings ›
   *Look*, and pressing one changes the window at once.
2. **The Hall** follows any first profile, however it was made, until *Start the guide* is pressed. It's kept in the
   preferences (`HallOpen`) meanwhile, so a player who quits comes back to the Hall, or to *No game found yet*, and
   *Play* still waits. A preferences file from before reads as closed, so a player who already had a profile never
   meets it. Its three lanterns are the first check of the game, read in three parts:
   - *Your game*: the game's folder and its program were found;
   - *Your saves and mods*: the documents folder was found;
   - *Nothing in the way*: nothing else stops the game. The mock's *Room for backups* isn't something DAORework
     checks yet, so it isn't said. When P2.9-17 checks the room on the drive before copying, the third lantern becomes
     *Room for backups*.

   *(Clarified 2026-12-30:)* a warning puts its lantern out too when it makes the lantern's words untrue and the player
   can put it right: a saves folder that is missing or isn't the game's, or something the game needs that isn't
   installed. It stays a warning, so *Play* still works, as the game makes its folder the first time it starts.
   OneDrive keeping the folder doesn't count: the folder was found, and a player may keep it there for good.
   The Hall checks again when the player comes back to the window, as both are put right outside it.

   They light one after another, 1.7 seconds apart as the mock has them, once the check is in; at once with motion off
   or in *Korcari*, which the window decides as it does for *Play*'s moment (ADR-0066 §2). All three lit says *All
   set*, with *Start the guide*. One that doesn't light says *Not ready yet* and *See what's wrong*, and the Hall
   lights the rest when a later check passes.
3. **No game found yet** is the Hall when its first lantern can't light: the compass, how to find the folder in
   Steam, *Choose the folder* (Settings › *Game folders*) and *Look again*, which looks on every drive again and uses
   the copy found. Where it finds more than one, *Game folders* lets the player choose; what goes wrong is said on the
   card.
4. **The guide** opens at the first step not done when *Start the guide* is pressed, so after the Hall that's
   usually *Add mods*. When the step it shows is done, on any page, it goes on by itself to the next step not done.
   *(Amended 2026-12-28 by the owner:)* once the first mod is in the Library, *Add mods* stays 1.7 seconds more, as long
   as a lantern takes to light in the Hall, so its book is seen on the bookcase. It isn't motion, so it's the same with
   motion off. *Next* or a lantern doesn't wait, and isn't moved again.
   A lantern goes to its step, and *Next* (*Not now* while the step isn't done) to the next.
   - *Add mods*: the empty bookcase. With new downloads, as *New downloads* finds them while it's looking
     (ADR-0034), the step lists them as cards, as the mock does: the first four, and a button to the rest on the *Add
     mods* sheet. Pressing a card, or dragging it onto the bookcase, adds it as a file dropped there is, looked at
     first (ADR-0039), and a card that got in isn't offered again. With none, the step's button opens the *Add mods*
     sheet. Files dropped on the bookcase are added as on Mods, and one that can't be added says so under it, while
     Mods says why.
   - The bookcase fills with books, one for each mod in the Library, from the top left until it's full, at about 50.
     A book's size and colour come from its mod's id, so it stays the same book, and its colours are the look's.
     *(Amended 2026-12-28 by the owner: it showed the first six mods' crests, which hung across the bookcase's frame in
     its own gold and read as banners, not as what fills a bookcase.)* *Korcari*, which has no bookcase, keeps the crests.
   - *Turn them on* shows the first six mods in the Library, two rows of three, each as its kind's crest: as many as fit
     the smallest window (720×480) with their switches. *See them all on Mods* goes to the rest.
     *Turn them on* gives each its switch, which shows its preview as on Mods, and a crest lifts once as its mod turns
     on.
   - With mods in the game but none in the Library, as hand-installed or Vortex's are, *Add mods* is done and *Turn
     them on* says they're in the game; its button, *Take them over*, does what Home's next step does, preview first.
   - *Play*: the doors, shut. Pressing them, or *Play*, starts the game, and *Play*'s moment opens them over the window
     (ADR-0066 §2). The guide is finished as ADR-0051 §3 says.
5. **Stills** where motion is off and in *Korcari* (ADR-0057 §3). A picture with no bare mark, such as the bookcase
   or the compass, isn't drawn in *Korcari* (ADR-0052 §6); on *Welcome* and *No game found yet* the words close up.
6. ***Play* waits** while *Welcome* or *No game found yet* shows, and in the Hall until its first lantern is lit.
7. **The keyboard** stays on the cards: when a card or a step goes with the button that had the focus, the new card's
   main button takes it, as it came, so a click shows no ring. On *Add mods* the first download card stands in for
   the step's button. A check mark that says *found* is a picture a screen
   reader reads after the check's name; a drawing with no name stays decoration.

## Consequences
- The first profile is named for the player. No profile can be renamed in the window yet; that's issue #421.
- Any first profile opens the Hall, which keeps *Play* waiting for a game whichever way the profile was made.
- The Hall reads the check the window already runs, so it adds no check of its own and can't disagree with
  Troubleshooting.
- A player with many mods sees a full bookcase and six on *Turn them on*; the rest are a button away, on Mods.
- The download cards read nothing new: a player who hasn't turned *New downloads* on gets the *Add mods* sheet, as
  before, where files from anywhere can be chosen.
- The guide's vector drawings (`GuideFind`, `GuideAdd`, `GuideSwitch`, `GuidePlay`) go, as ADR-0066 §7 said.

## Alternatives considered
- **Ask the first profile's name:** as every later profile is named, but one more question before the game is
  found, which the owner turned down.
- **A check for each lantern:** three checks where one does, and slower for no more truth.
- **The guide staying on a step done until *Next*:** what the mock showed, but one more press for every step, which
  the owner turned down.
- **Opening the *Add mods* sheet from the step:** one place for every way to add, but the mock's cards show the
  downloads where the bookcase is.
