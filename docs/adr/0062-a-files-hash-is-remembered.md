# ADR-0062: A file's hash is remembered while it stays the same

- **Status:** Accepted (by the owner, 2026-12-08, merging #297; confirmed 2026-12-19)
- **Date:** 2026-12-08

## Context
Every refresh of the Mods tab hashes files it hashed a moment before. *Found in your game* hashes each hand-placed file
that could be a Library mod's, planning a change hashes every file the change touches, and the Fixes tab hashes the
install folder's files in play. A change refreshes all of them, so the same unchanged files are read in full again and
again. `RealScaleLibrary` hides the cost, since its files are a few bytes; a real override folder holds textures of
tens or hundreds of megabytes. P2.6-50 asks for a file to be hashed again only when its size or time has changed.

A remembered hash can be wrong. A file can change and keep both its size and its last-write time: a tool can set the
time back, an archive can be unpacked with its own times, and a second write within one tick of the file system's clock
(two seconds on FAT and exFAT) leaves the time as it was. Git meets the same problem in its index and calls it racy
timestamps. The SDD says nothing about keeping a file's hash, so this needs a rule.

## Decision
1. **`RememberedHashes` keeps each file's hash with its length and last-write time**, in memory, one for the whole
   app. A file whose length or time differs from what was kept is hashed again.
2. **Only reading and planning use it:** `DocumentsScanner` (*Found in your game*, planning a change or an adoption) and
   `InstallFolderFiles.HashAsync` (the Fixes tab). Every check made right before a file is written, moved, deleted,
   backed up or restored hashes it fresh, as before: `DocumentsDeploymentWriter`, `DocumentsFileMover`,
   `FolderDeploymentBackupStore`, `BackupRestorer`, `MovedFileRestorer`, the Library and the importer.
3. **Before a change starts, every file its plan relied on is read again** (`PlanHashesCheck`, through
   `IFreshHashes`, in `ApplyModPlan` and before `ApplyFix` saves the record of a fix plan that changes no file). A writer checks the files it changes, but a plan also records files it leaves alone: those already as
   the mod has them, and those adopted where they are. If one of those no longer has the hash the plan took, the change
   stops before anything is backed up or written, and says the file changed after the plan was made. What is read again
   replaces what was remembered, so the plan made next sees each file as it is. A wrong remembered hash can therefore
   only make a plan that is then refused: it can never let a player's file be written over or recorded as a mod's.
   A hash read from the file a moment ago, and not yet given out from memory, isn't read twice: it is as fresh as a plan
   was before this decision, so a command that plans and applies at once reads each file once.
   A file the plan only carries over from the record, with the same hash and mod, the plan never read, so it isn't read
   again either. One changed outside DAORework, such as a `d3d9.dll` another tool replaced after DXVK, stays as the
   Fixes tab shows it and doesn't stop a change that leaves it alone. The owner's DAO Lib run on 2026-12-08 found this.
4. **A hash is only remembered when the file has settled**: its last write is at least two seconds older than the
   moment it was hashed, and its length and time are the same after the read as before it. A file still being written,
   or written twice within one tick, is hashed every time until it has settled.
5. **Nothing is saved.** The first read after DAORework starts hashes every file, as before, so a change made while
   DAORework was closed is always seen.

## Consequences
- A refresh after a change reads only the files that changed, and planning a change reads none it read before. The rest
  cost one look at their size and time. Applying a change reads again each file whose hash its plan took from memory.
- A file changed in a way that keeps its size and time, after it settled, shows as it was until it changes again, a
  change reads it again, or DAORework starts again. *Found in your game* can then match it to the wrong Library mod,
  and a change planned from it is refused with "changed after the plan was made", which leaves everything as it was
  and puts the right hash in memory for the next plan.
- Settling is measured with this PC's clock against the time the file's own drive stamped. On a network drive whose
  clock runs behind, a file written a moment ago can look settled already; the check before a change still catches it.
- Memory grows by one small entry for each file hashed, a few megabytes for tens of thousands of files, until
  DAORework closes. A file that is gone leaves its entry behind, which costs nothing but its size.
- The command line runs one command a process, so it remembers nothing between commands and reads each file once, as
  before: no gain there, and no risk.
- The second half of P2.6-50, a swap that moves files instead of copying and backing them up (ADR-0039), is not part
  of this decision.

## Alternatives considered
- **Save the hashes with the Library:** the first read after start would be quick too, but a saved hash outlives the
  time nobody watched, such as a texture tool run while DAORework was closed. It can be added later if the log shows the
  first read is what's slow.
- **Watch the folders for changes:** a watcher drops events when its buffer fills, and on network drives and under
  Proton, and a missed event leaves a wrong hash with nothing to correct it. Size and time are checked on every read.
- **Use it for writes too:** a wrong hash there could write over a file the player changed. Writes are rare, and
  hashing before them is what keeps them safe.
- **Size alone:** a texture edited in place usually keeps its size.
