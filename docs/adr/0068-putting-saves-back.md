# ADR-0068: Putting saves back from a backup

- **Status:** Proposed. It changes a promise kept since Phase 1, that the saves folder is only ever read, so the owner
  accepts it before P2.11-17 is built.
- **Date:** 2026-12-14

## Context
The Saves tab backs saves up, keeps the newest ones and lists them, but a player who wants one back has to open the
zip and copy files into the right folder by hand, with the game closed. The owner asked (2026-12-09) for DAORework to
put them back, and P2.11-17 waits for this ADR.

What there is today:
- **The backups** (`ZipSaveBackupStore`): `save-backups\<profile>\<time>-<4 hex>.zip`, each holding the profile's
  `Characters` folder as `Characters/...` and a `manifest.json` (schema 1: the profile, the time, each file's path and
  size; no hashes). Retention deletes only DAORework's own older backups, and only after a new one exists.
- **The promise:** `BackupSaves` and `ISaveBackupStore` say the saves are only read, and Phase 1's gate was audited on
  it (*the saves and the install are only read*). The saves folder is found through the profile
  (`DocumentsDirectoryResolver`), never assumed to be on `C:`.
- **The pattern for changes** (SDD §1, safety of user data): plan → confirm → backup → apply → verify, every change in
  History with *Undo* ([ADR-0026](0026-workflow-first-layout.md) §1, §2: *a new kind of change (save restores…) adds
  entries to History in the same shape*). Mod changes have one writer to the documents folder (`IDeploymentWriter`),
  a journal written before the first change (`ApplyJournal`), and fault-injection tests that stop at every step
  ([ADR-0014](0014-fault-injection-exit-gate.md)).
- **Nothing checks that the game is running.** A mod change doesn't need to, but the game writes saves while it runs.
- **A backup is a zip a player can reach.** Anyone can drop a zip into `save-backups`, so its entries can't be
  trusted to stay inside `Characters`.

## Decision

### 1. What *put back* does
- **A whole backup, never a delete.** Each file in the backup goes back to the same place under the profile's
  `Characters` folder. A file that is the same already is left alone. A save that isn't in the backup stays where it is,
  so putting back an old backup never takes away a newer save: the player picks which one to load in the game.
- **Only `Characters`.** Each entry must sit under `Characters/`, with no `..`, no drive or root, and a name Windows
  allows (`WindowsFileNames`); once joined, its full path must still be inside the `Characters` folder. A backup with
  any other entry is refused whole, before anything is written.
- **Not while the game runs.** A new port in Infrastructure says whether `daorigins.exe` or `DAOriginsLauncher.exe` is
  running (the only `Process` use stays there). If either is, nothing is written: *Close the game first.*

### 2. Its preview
*Put these saves back* on a backup's row opens a preview, as every change does:
- what comes back, by character: *Lyra: 3 saves come back*;
- what is newer and stays: *2 saves are newer than this backup and stay as they are*;
- nothing else: the backup taken first isn't mentioned (VOICE rule 3), and paths and sizes sit behind *Details*.

The main button is *Put them back*. A backup with nothing different says *These saves are already in your game* and has
no button.

### 3. Backup first, then a journal, then the writes
1. **A backup of today's saves** is taken with the same store, marked in its manifest as
   `"Reason": "before-put-back"` with the name of the backup being put back. It is the *before* that History's *Undo*
   uses. If it can't be written, nothing else happens.
2. **A journal**, `save-backups\<profile>\put-back.json`, names both backups and is written before the first file.
3. **Each file** is written to a `.tmp` beside its place and moved over it, so a save is never half written. Each file's
   hash is checked after the move: against the manifest's hash (schema 2, below), or for a schema 1 backup against the
   hash of the bytes read from the zip.
4. **The journal is deleted** when every file is checked.

If DAORework stops part-way, the next start finds the journal, and the Saves tab says *Putting saves back didn't finish*
with two buttons: *Finish putting them back* (safe to repeat: files already back are the same and are left) and *Put
today's saves back*, which puts back the backup from step 1. Nothing else on the Saves tab runs until one is chosen.

### 4. One writer, and its record
- **One writer:** a new `ISavesFolderWriter` port is the only code that writes into a saves folder, and only the
  put-back use cases call it. An architecture test holds both, as it does for `IDeploymentWriter`.
- **History:** each backup marked `before-put-back` is one entry: *Put back your saves from Today, 18:05*, with *Undo*.
  *Undo* is putting that backup back, with its own preview and its own backup first, so an undo can be undone too.
- **Manifest schema 2:** adds each file's SHA-256 and, for a backup taken first, `Reason` and `PutBackFrom`. Schema 1
  backups are still read and can still be put back.
- **Retention:** putting back never deletes a backup. *Back up now* keeps the newest *n* of the player's own backups
  and, apart from them, the newest *n* taken before a put-back, so it can't delete the *before* of a recent put-back. An
  entry whose backup is gone says *Its backup was removed* and has no *Undo*.

### 5. The command line
`saves put-back <backup>` shows the preview, asks, backs up and puts back, with `--profile`, `--dry-run` (the preview
only) and `-y|--yes`, as `fixes apply` does. `saves recover --finish|--rollback` settles one that stopped part-way, as
`mods recover` and `fixes recover` do. `saves list` marks a backup taken first. New diagnostic codes, added when it's
built: `DAO_SAVE_PUT_BACK_GAME_RUNNING`, `DAO_SAVE_PUT_BACK_FAILED`, `DAO_SAVE_PUT_BACK_UNFINISHED` and
`DAO_SAVE_BACKUP_UNSAFE_ENTRY`.

## Consequences
- **Phase 1's promise changes in words, not in spirit:** the saves folder is written by one port, only after a backup of
  what's there, and never has a file deleted. ROADMAP's audited line, `BackupSaves`' and `ISaveBackupStore`'s comments,
  SDD's domain table, VOICE's words and the README's *What it does* are updated in the PR that builds it.
- **Fault injection** ([ADR-0014](0014-fault-injection-exit-gate.md)) adds a run that stops at every step of §3,
  and checks that both §3 choices leave the saves as one of the two backups.
- **A store's cloud sync** may bring its own copy of a save back after DAORework puts one back. Whether Steam, GOG or
  the EA App syncs this game's saves is checked in the real runs (`docs/testing/`) before 0.9.0, and the preview gains
  one line if any does.
- **Verify** (`scripts/verify-real-install.ps1`) gains a put-back of a backup of scratch saves, never the owner's own.
- The build order is §1 and §2's rules in Core, the writer, the use cases (plan, put back, recover), the command line,
  then the Saves tab and History. It stays within P2.11-17.

## Alternatives considered
- **Pick characters or single saves to put back:** more of a preview to learn; a later change to this ADR if players
  ask, since a whole backup that deletes nothing already can't lose a save.
- **Make the saves folder match the backup exactly (deleting newer saves):** the only way a put-back could lose a save.
- **Reuse `DeploymentBackup` and the mod journal:** they record what DAORework *placed*, and a player's saves were never
  placed. A save backup already is the *before*, so a second record of the same files would only drift.
- **Ask the player to close the game, without checking:** a save written during the put-back would be lost or mixed.
- **Keep it by hand (open the zip):** what the owner asked to end.
