# ADR-0068: Putting saves back from a backup

- **Status:** Accepted (by the owner, 2026-12-19). It changes a promise kept since Phase 1, that the saves folder is
  only ever read. The owner's answers of 2026-12-22 are at the end. The owner accepted the amendment after them on
  2026-12-28.
- **Date:** 2026-12-14

## Context
The Saves tab backs saves up, keeps the newest ones and lists them, but a player who wants one back has to open the
zip and copy files into the right folder by hand, with the game closed. The owner asked (2026-12-09) for DAORework to
put them back, and P2.11-17 waits for this ADR.

What there is today:
- **The backups** (`ZipSaveBackupStore`): `save-backups\<profile>\<time>-<4 hex>.zip`, each holding the profile's
  `Characters` folder as `Characters/...` entries and a root `manifest.json` (schema 1: the profile, the time, each
  file's path and size). `SaveBackup` knows only a backup's path, time and size, and retention (`Expired`) keeps the
  newest *n* of them all. Retention deletes only DAORework's own older backups, and only after a new one exists.
- **The promise:** `BackupSaves`, `ISaveBackupStore`, the `saves` command's help and SDD §8.5 say the saves are only
  read, and Phase 1's gate was audited on it. The saves folder is found through the profile
  (`DocumentsDirectoryResolver`), never assumed to be on `C:`, and may itself sit behind a junction or OneDrive.
- **The game reuses its save folders.** A character's `Saves` holds `QuickSave`, `AutoSave` and `Slot_n` folders
  (`GamePaths`), written again each time. A backup's `QuickSave` is the same path as today's.
- **The pattern for changes** (SDD §3, 1. *Safety of user data*): plan → confirm → backup → apply → verify, every change
  in History with *Undo* ([ADR-0026](0026-workflow-first-layout.md) §1, §2: *a new kind of change (save restores…)
  adds entries to History in the same shape*). Mod changes read every file again before writing (`PlanHashesCheck`),
  run through a journal (`JournaledApplyRunner`), and a rollback gives exactly the state before
  ([ADR-0014](0014-fault-injection-exit-gate.md), whose tests kill the process at every write through `IFileSystem`).
- **Nothing checks that the game is running.** A mod change doesn't need to, but the game writes saves while it runs.
- **A backup is a zip anyone can reach.** A player may drop a shared "save pack" into `save-backups`, so its entries are
  untrusted: they could climb out of `Characters`, name an NTFS stream (`x.das:hidden`), or carry a program.

## Decision

### 1. What *put back* does
- **A whole backup.** Each save file in it goes back to the same place under the profile's `Characters` folder, and a
  file that is the same already is left alone. A file at the same path is replaced, so today's `QuickSave` and
  `AutoSave` become the backup's; the preview says so (§2). A save at a path the backup doesn't have stays.
- **Safe entries only**, checked before anything is written; one bad entry refuses the whole backup:
  - the one root `manifest.json` is read, never written; every other entry is a file (not a folder entry) under
    `Characters/` that passes `ModPath.IsSafe` and `WindowsFileNames.AreKept`, with no `:` anywhere;
  - no two entries differ only by case, and no entry is a program (`ProgramFiles`, [ADR-0018](0018-mod-safety.md):
    by its extension or an `MZ` header);
  - the zip's entries are what get written. Each is copied no further than its declared size, and the backup is refused
    if the free space on the saves drive and the app-data drive can't hold it and the backup of today's saves (§3).
- **Inside `Characters`, checked as it's written.** The joined full path must start with the `Characters` folder and a
  separator. Every folder *below* `Characters` that a file goes into must not be a junction or link (checked at write
  time); `Characters` and the folders above it may be, as they come from the profile.
- **Not while the game runs.** A new port in `Application/Abstractions`, with its adapter in Infrastructure (the only
  `Process` use for it), says whether the profile's game or launcher, or `daorigins.exe` or `DAOriginsLauncher.exe`, is
  running. It's asked before §3's step 1, before the journal and before each file. If the game is running, nothing more
  is written: *Couldn't put the saves back: the game is running. Close it, then try again.*
- **A backup is named by its file name**, as `saves list` shows it, resolved only inside `save-backups\<profile>\`; a
  name with a separator, `..` or a drive is refused. The profile is the one whose folder holds the zip, never the
  manifest's `ProfileName`.

### 2. Its preview
*Put these saves back* on a backup's row opens a preview, as every change does:
- what comes back, by character: *Lyra: 3 saves come back*;
- what is replaced: *Your quick save and autosave go back to this backup's*, and *1 save in Slot 4 is replaced*;
- what stays: *2 saves are newer than this backup and stay as they are*;
- nothing else: the backup taken first isn't mentioned (VOICE rule 3), and paths and sizes sit behind *Details*.

The main button is *Put them back*. At that click the folder is read again; if it changed since the preview, nothing is
written and the preview is shown again, as `PlanHashesCheck` does for mods. A backup with nothing different says *These
saves are already in your game* and has no button.

### 3. Backup first, then a journal, then the writes
1. **A backup of today's saves**, taken with the same store and named `<time>-<4 hex>-before.zip`. Its manifest
   (schema 2) adds `PutBackFrom` (the backup's file name) and `Created`: the paths the put-back adds that weren't there.
   With no saves yet (a new PC, a reinstall), it holds only its manifest, so *Undo* still works. If it can't be written,
   nothing else happens. A put-back never runs retention.
2. **A journal**, `save-backups\<profile>\put-back.json`, names both backups by file name, written before the first
   file. While it exists, *Back up now*, `saves backup` and another put-back are refused, as `PlanModChange` refuses
   while a mod change is unfinished.
3. **Each file** is written to a new `.tmp` beside its place (`CreateNew`, so a planted link isn't followed), its hash
   is checked against the bytes read from the zip, and only then is it moved over the old file. A bad write leaves the
   old save where it was.
4. **The journal is deleted** when every file is in place.

If DAORework stops part-way, the next start finds the journal, and the Saves tab says *Putting saves back didn't finish*
with two buttons. *Finish putting them back* is safe to repeat: files already back are the same and are left.
*Put back the saves you had before* puts the before backup back and deletes each file in `Created` whose bytes are
still the put-back's copy, so the folder is exactly as it was. Both delete this put-back's leftover `.tmp` files, and
nothing else on the Saves tab runs until one is chosen.

### 4. One writer, and its record
- **One port for writing saves:** a new `ISavesFolderWriter`, used only by the put-back runner. A new architecture test
  holds that only that runner depends on it. The runner (writer and journal), like `JournaledApplyRunner`, is shared by
  putting back, *Finish* and *Put back the saves you had before*; a new `ISaveBackupReader` port reads a backup's
  entries, so `ISaveBackupStore` gains no behaviour.
- **History:** each `-before` backup is one entry: *Put back your saves from Today, 18:05*, with *Undo*. *Undo* is the
  same as *Put back the saves you had before*, with its own preview and its own backup first, so an undo can be undone.
  A file in `Created` that the player has saved over since is kept, and the preview says so. A put-back entry has
  *Undo* only; *Undo to here* on Mods or Fixes never reaches it.
- **Retention:** `SaveBackup` gains its kind from the file name (`-before` or not), and `Expired` keeps the newest *n*
  of each kind, so *Back up now* never deletes the *before* of a recent put-back. An entry whose backup is gone says
  *Its backup was removed* and has no *Undo*. Schema 1 backups are still read and can still be put back.

### 5. The command line
`saves put-back <backup-file>` shows the preview, asks, backs up and puts back, with `--profile`, `--dry-run` (the
preview only) and `-y|--yes`, as `fixes apply` does. `saves recover --finish|--rollback` settles one that stopped
part-way, as `mods recover` and `fixes recover` do. `saves list` marks a `-before` backup. New diagnostic codes, added
when it's built: `DAO_SAVE_PUT_BACK_GAME_RUNNING`, `DAO_SAVE_PUT_BACK_FAILED`, `DAO_SAVE_PUT_BACK_UNFINISHED`,
`DAO_SAVE_PUT_BACK_CHANGED` and `DAO_SAVE_BACKUP_UNSAFE_ENTRY`.

## Consequences
- **Phase 1's promise changes in words, not in spirit:** the saves folder is written by one port, only after a backup of
  what's there, and the only files ever deleted are ones the put-back itself added, while a copy of each is still in
  its backup. The PR that builds it updates ROADMAP's audited line, the comments on `BackupSaves` and
  `ISaveBackupStore`, the `saves` help in `CliConfiguration`, SDD's domain table, §5, §8.5 and §8.6, VOICE's words
  (*Put everything back* stays [ADR-0042](0042-finding-the-problem-mod.md)'s), and the README's *What it does*.
- **Fault injection** ([ADR-0014](0014-fault-injection-exit-gate.md)) adds a run that stops at every write of §3. The
  writer and the store write only through `IFileSystem`, the game port is faked as not running, and the state checked
  includes `save-backups\<profile>`. After *Finish*, every file of the backup is in place; after *Put back the saves
  you had before*, the folder is exactly as before; either way no `.tmp` is left.
- **A store's cloud sync** may bring its own copy of a save back after DAORework puts one back. Whether Steam, GOG or
  the EA App syncs this game's saves is checked in the real runs (`docs/testing/`) before 0.9.0, and the preview gains
  one line if any does.
- **Verify** (`scripts/verify-real-install.ps1`) gains a put-back of a backup of scratch saves, never the owner's own.
- **Build order**, within P2.11-17: §1's rules in Core; `ISaveBackupReader`, the game port and `ISavesFolderWriter`
  with their adapters; the kind on `SaveBackup` and `Expired`; the runner; the use cases (plan, put back, recover);
  the command line; then the Saves tab and History. Each use case keeps to five dependencies.

## Alternatives considered
- **Never replace a file, only add missing ones:** the game reuses `QuickSave`, `AutoSave` and its slots, so the saves
  a player most often wants back would never come back.
- **Make the saves folder match the backup exactly (deleting saves it doesn't have):** the only way a put-back could
  take away saves the player made after the backup.
- **Pick characters or single saves to put back:** more of a preview to learn; a later change to this ADR if players
  ask.
- **Store each file's SHA-256 in the manifest:** a second way to check a write. The bytes read from the zip already
  check every backup, old or new.
- **Reuse `DeploymentBackup` and the mod journal:** they record what DAORework *placed*, and a player's saves were never
  placed. A save backup already is the *before*.
- **Ask the player to close the game, without checking:** a save written during the put-back would be lost or mixed.
- **Keep it by hand (open the zip):** what the owner asked to end.

## The owner's answers, 2026-12-22
Four questions from [PR 425](https://github.com/arastella625/DAORework/pull/425), answered by the owner.
- **An undone put-back leaves History**, as an undone mod or fix does. This changes §4, where its entry stayed. The undo
  is an entry of its own and stays, so an undo can still be undone.
- **A save made after a put-back stopped part way is kept**, whichever way out is chosen, and Saves says so.
- **The backup taken first shows in the Backups list**, marked *The saves you had before you put others back*.
- **_Undo_ on a put-back older than another warns on its sheet**: *You've put saves back again since then. This goes back
  to before that too.* It stays *Undo*, not *Undo to here*: the newer one keeps its line and its own *Undo*.

How the first is built: when the saves from before a put-back are back, by *Undo* or by *Put back the saves you had
before*, §3's journal isn't deleted but moved to `<that backup's name>.undone` beside it. It's one move, so a stop can't
leave History and the saves disagreeing. That backup stays, and its mark is deleted with it. An undo's entry says *Put
back the saves you had before*, as its preview does, so it isn't taken for the one that left.

## Amendment, 2026-12-22 (accepted by the owner, 2026-12-28)
Building it, and the review of [PR 425](https://github.com/arastella625/DAORework/pull/425), turned up what the decision
above doesn't settle. This is what the code does. Where it differs from the text above, this is newer.

### Adds to §1 and §2
- **Each save's own checksum in the zip is checked** before anything is written, so a damaged backup is refused whole.
- **A save comes back with its own time**, the one its backup has for it, not the time it was put back.
- **A program or a shortcut among the saves goes into no backup**, as §1 refuses a backup that holds one. *Back up now*
  leaves it out and names it. The backup taken first leaves it out too, and a put-back never touches it, so *Undo* still
  gives exactly what there was. A put-back is refused, naming the file, only when a program sits where a save would go.
- **The preview finds what would stop it part way:** that program, a folder that is a link, or a read-only save.

### Adds to §3
- **One at a time.** A put-back, settling one, and every backup hold one lock from start to end; a second is refused in
  plain words. It's an empty file in DAORework's own `locks` folder, never in the saves folder, held open and named
  after the *real* saves folder. So two profiles, or a link to the same folder, share it, and it's let go when DAORework
  is killed. The backup taken first runs under the put-back's own lock.
- **An unfinished put-back stops every profile on that saves folder**, not only the one it was started under, and can be
  settled from any of them.
- **The journal also names the saves folder it was writing.** After another documents folder is chosen, settling is
  refused and *Details* names the first one: nothing is written into a folder the put-back never touched.
- **On the disk before it counts.** The backup, the journal and each save are written through to the disk itself before
  they are moved into place, so a power cut can't keep the move and lose the bytes.
- **A save that's in no backup is never written over when settling**, such as one made after the stop. With the backup
  taken first gone, *Finish* also leaves each save that differs, and the page no longer says nothing is lost.
- **A third way out, when neither of the two can work:** the journal can't be made out, or it was in another folder.
  Saves says the saves may be mixed, names the backup taken first when there is one, and has one button, *Keep my saves
  as they are*, which asks first. No save changes. The journal is moved aside, not deleted, and Saves works again.

### Adds to §4 and §5
- **A backup that *Undo* needs is kept:** retention never deletes the one a kept `-before` backup was put back from, so
  there can be a few more than *n*.
- **An *Undo* with nothing to do still ends its line.** The saves can be as they were already: that backup was put back
  by hand, or DAORework was stopped between §3's backup and its journal, so nothing was ever put back. The sheet says none
  of the saves change and offers *Remove from History*. No backup is made, as no save is written, so it
  needs no room on the drive either.
- **A `-before` backup put back by hand says its time in History.** *Put back the saves you had before* is for an undo.
  The backup taken first says which it was (`IsUndo` in its manifest), so that holds after the other put-back is undone
  or its backup is gone.
- **Backups left half made** (`.zip.tmp`) by a stop are deleted when the next backup is made, and a half-written save
  never goes into a backup.
- `saves recover --keep` is the third way out. New code: `DAO_SAVES_BUSY`.
