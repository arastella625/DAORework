# ADR-0059: One reading of the Library for each refresh

- **Status:** Accepted (by the owner, 2026-12-08, merging #292)
- **Date:** 2026-12-08

## Context
After a change, the Mods tab refreshes its panels one after another, and when a profile is picked it loads them the
same way. Several of those panels each ask `IModLibrary.ListAsync` for the whole Library, which reads and parses every
`library/<modId>.mod.json`. Counted on `RealScaleLibrary` (P2.6-47), turning one mod on read the Library 5 times: once
for the backup, then 4 more while *Your mods*, *Arrange* (twice) and *Found in your game* refreshed. Picking a profile read
it 4 times. With 140 mods that is over 500 files read and parsed again to show what a single read already knew, and the
parsing runs on the window's thread (P2.6-44).

Nothing in the SDD says how panels may share what they read, so this needs a rule.

## Decision
1. **A refresh opens a reading, and the Library is read once in it.** `ILibraryReading.Begin()` opens one for the flow
   that calls it, until it is disposed. Inside it, `IModLibrary.ListAsync` returns the list the reading first read. The
   Mods tab opens one around its refresh after a change and around picking a profile, and nowhere else.
2. **A reading ends with its refresh.** Nothing is kept between readings, so a refresh never shows less than a fresh
   read would have shown at its start. A reading opened inside another changes nothing, and the outer one ends it.
3. **Only the flow that opened a reading uses it.** It lives in an `AsyncLocal`, so work running beside the refresh,
   such as an import, reads the Library itself. Work that started inside the reading and runs on after it ends reads the
   Library itself too.
4. **Adding to the Library through `IModLibrary` forgets what the reading read.** `ImportAsync` and
   `StoreCombinedAsync` clear the list, so a read after them sees what was added. A read that fails or is cancelled is
   not kept.
5. **Where it lives.** `SharedLibraryReading` (Infrastructure) wraps `FolderModLibrary` and is both `IModLibrary` and
   `ILibraryReading`, so every use case reads through it without changing. The command line never opens a reading, so it
   reads as before.

## Consequences
- Turning a mod on reads the Library twice instead of 5 times, and picking a profile once instead of 4 times.
  `ReloadWorkTests` holds both counts.
- A refresh sees the Library as it was when its first panel read it. A `mod.json` changed by another program during
  that refresh shows at the next one, as it would have if the refresh had run a moment earlier.
- Four things write the Library without going through `IModLibrary`: *Remove from Library* (`IModRemover`), *Keep this
  one* and *Keep one of each* (`RemoveCopies`), adoption (`AdoptCandidate`) and copying from Vortex (`CopyVortexMods`).
  None runs inside a reading: each finishes its change before the refresh that follows opens one. Any new writer that
  could run inside one must go through `IModLibrary`, or end the reading.
- The documents folder is still read by more than one panel in a refresh. Sharing that reading would be a later task,
  if the counts show it is worth it.

## Alternatives considered
- **Keep each `mod.json` until its size or time changes.** It would need no reading to open, but a time that didn't
  change after a write would show an old mod, the same doubt that sends P2.6-50 to its own ADR.
- **Read the Library in the Mods tab and pass the list to each panel.** The use cases that read it (`PlanModChange`,
  `ReadLoadOrderDetails`, `ScanForAdoption`, `ListLibrary`) would each need a second way in, for one caller.
- **Keep the list until DAORework writes the Library.** Removal and adoption write it without `IModLibrary`, so the list
  would go stale without anything noticing.
