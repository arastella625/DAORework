# ADR-0062: A file's hash is remembered while it stays the same

- **Status:** Accepted (by the owner, 2026-12-08, merging #297; confirmed 2026-12-19)
- **Date:** 2026-12-08, amended 2026-12-22: hashes are saved between starts (§5), on the owner's yes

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
1. **`RememberedHashes` keeps each file's hash with its length and last-write time**, one for the whole app, in memory
   and between starts (§5). A file whose length or time differs from what was kept is hashed again.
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
   *(Added 2026-12-28, from the review of §5, since a wrong hash now outlives a restart.)* Five more are read again:
   - a file the plan drops from the record without touching it, as changed or gone. If it's as DAORework left it after
     all, the change stops, or the file would stay in the game with no record of it;
   - what a swap that only changes the record relied on (`RecordSwap`, ADR-0039);
   - while planning a change to mods, a recorded file that looks changed (`RecordedCopies`). It would block the plan,
     and a blocked plan never gets to the check before a change;
   - while the Fixes tab reads its status, a recorded file that looks changed. It would hide the fix's switch, so no
     change could start and get to that check;
   - before the Library says a mod's program file changed, that file. The mark would stay until the next change.
4. **A hash is only remembered when the file has settled**: its last write is at least two seconds older than the
   moment it was hashed, and its length and time are the same after the read as before it. A file still being written,
   or written twice within one tick, is hashed every time until it has settled.
5. **Hashes are saved between starts**, in `file-checks.json` in DAORework's data folder. *(Amended 2026-12-22 by the
   owner. First written as "Nothing is saved", so that a change made while DAORework was closed is always seen. On the
   owner's own game that first read was 6,437 files, 7.8 GB, from a spinning drive: 3 min 47 s at every start.)*
   - What is saved is what §4 lets be remembered: a settled file's full path, length, last-write time and hash.
   - **A saved hash counts as one taken from memory**, so §3 reads the file again before any change that relies on it.
     No hash from an earlier start is ever trusted for a change.
   - It is saved when a read ends, and every 30 seconds during a long one, so closing DAORework part way through the
     first read keeps most of it. The whole file is replaced at once (SDD §8.4), so it's never half written.
   - It is only a shortcut. When it is missing, can't be read or comes from a newer DAORework, every file is read, as on a
     first start. When it can't be saved, the next start is slow. Both go in the log, and neither stops anything.
   - After a read of a folder, hashes of files that are gone from that folder are dropped. Files elsewhere are left alone,
     since a drive that isn't plugged in looks the same as files that are gone. When the folder itself isn't there,
     nothing is dropped.

## Consequences
- A refresh after a change reads only the files that changed, and planning a change reads none it read before. The rest
  cost one look at their size and time. Applying a change reads again each file whose hash its plan took from memory.
- A file changed in a way that keeps its size and time, after it settled, shows as it was until it changes again, a
  change reads it again, or `file-checks.json` is deleted. Starting DAORework again no longer puts it right. *Found in
  your game* can then match it to the wrong Library mod, and a change planned from it is refused with "changed after the plan was made", which leaves everything as it was
  and puts the right hash in memory for the next plan.
- Settling is measured with this PC's clock against the time the file's own drive stamped. On a network drive whose
  clock runs behind, a file written a moment ago can look settled already; the check before a change still catches it.
- Memory and `file-checks.json` grow by one small entry for each file hashed, a few megabytes for tens of thousands of
  files.
- The first start after this, and the first after `file-checks.json` is deleted, is as slow as before.
- The command line shares the saved hashes, so planning a change there is quick too. Making one reads again what its plan
  took from them. With the window open at the same time, the last to save wins: the other's new hashes are read again
  later, and none is ever wrong for it.
- `file-checks.json` holds full paths, which can hold a user name. It never goes in the support file.
- The second half of P2.6-50, a swap that moves files instead of copying and backing them up (ADR-0039), is not part
  of this decision.

## Alternatives considered
- **Save nothing, and read everything at each start** (the first version of §5): it also sees a file changed while
  DAORework was closed that kept its size and time. The log showed the first read is what's slow, and §3 already keeps
  such a file safe, so the wait bought only a truer list.
- **Save the hashes with the Library:** they describe the game's folders, not the Library's mods, and the Fixes tab's
  are of the install folder.
- **Start with the saved hashes, then read everything again in the background:** it would find such a file, but it keeps
  a spinning drive busy for minutes at every start, while the player is trying to play.
- **Watch the folders for changes:** a watcher drops events when its buffer fills, and on network drives and under
  Proton, and a missed event leaves a wrong hash with nothing to correct it. Size and time are checked on every read.
- **Use it for writes too:** a wrong hash there could write over a file the player changed. Writes are rare, and
  hashing before them is what keeps them safe.
- **Size alone:** a texture edited in place usually keeps its size.
