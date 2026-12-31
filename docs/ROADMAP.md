# Roadmap and Project Plan

This is the **strict path**. Phases run in order. A phase starts only when the
previous phase's **exit gate** is met in full. There is no partial credit and no
"we'll fix it in the next phase". Every task is a small PR that meets the
[Definition of Done](ENGINEERING_STANDARDS.md#8-definition-of-done).

Task IDs are stable: reference them in branch names and commits (`refactor/P0-07-cli-commands`).

Pull request numbers below (#1 to #160) refer to the project's development history before it moved to its public
repository on 2026-10-31. That history is kept privately; every decision it made is in `docs/adr`.

---

## The road to 1.0

*Decided by the owner on 2026-11-11, after 0.6.0 (P2.9-01). Players see it at
[daorework.dilly-world.net/roadmap](https://daorework.dilly-world.net/roadmap) ([ADR-0047](adr/0047-a-roadmap-page-for-players.md)),
which changes in the same PR as this section.*

**1.0 means:** a player of any skill, on any Windows copy of the game, can hand DAORework their whole setup and trust it
without help. In practice, four promises:

1. **Proven, not only tested.** Real runs on Steam, GOG and EA App copies, and players from outside the project through
   the whole flow.
2. **It installs what players use.** Mods that run inside the game (DAO Lib and mods like it) and add-ins that compete with each
   other, including those Vortex placed.
3. **It explains conflicts from the inside.** Which rows of a game table and which talk-table lines two mods both
   change, not only that they share a file.
4. **It keeps its word.** What 0.3.0 onward wrote (profiles, the Library, History) is read by every later version,
   the command line and diagnostic codes stay stable, and a player who says yes hears about new versions in the window
   and, once its ADR is accepted, can update from it.

The phases below still run in order, but in this order from here, each a release:

| Release | Theme | Tasks |
|---|---|---|
| 0.7.0 | Mods that run inside the game, add-ins, and what players asked for on 0.6.0 | Phase 2.8 (P2.8-04 to P2.8-09), P2.5-23 ([#72](https://github.com/arastella625/DAORework/issues/72)), *Remove from Library* ([#265](https://github.com/arastella625/DAORework/issues/265)) and options inside a mod ([#266](https://github.com/arastella625/DAORework/issues/266)), with 0.6.x's fixes: [#204](https://github.com/arastella625/DAORework/issues/204), [#205](https://github.com/arastella625/DAORework/issues/205), [#107](https://github.com/arastella625/DAORework/issues/107), [#98](https://github.com/arastella625/DAORework/issues/98), P2.5-37 and P2.5-38. P2.5-31's add-ins ([#116](https://github.com/arastella625/DAORework/issues/116)) are carried forward until a real `.dazip` deployment by Vortex can be checked |
| 0.8.0 | Makes sense | Phase 2.10 (P2.10-02 to P2.10-07), with P2.9-03 (the cozy guide) moved in |
| 0.9.0 | The window, made | Phase 2.11: the whole window drawn with DAORework's own art, from the mock the owner settled, with small moments that move (which you can turn off), *See what it adds* on a mod, and putting saves back from a backup. Its tasks are in [Phase 2.11](#phase-211-the-window-made), and its plan is [ADR-0066](adr/0066-the-window-made.md) |
| 0.10.0 | Conflicts from the inside, and the release candidate | P3-01's GFF and TLK readers, P3-08, P3-09, and combining tables whose changes don't overlap once [ADR-0040](adr/0040-combining-more-than-one-file.md) is decided; P2.9-04 and P2.9-05; access and comfort, P2.9-09 to P2.9-17; and new versions in the window, P3-06 ([ADR-0035](adr/0035-opt-in-update-check.md)) and P2.9-18 |
| 1.0.0 | Ready for everyone | P2.9-07: Phase 2.9's exit gate |

**After 1.0:** Phase 2.7 (Steam on Linux), unless a Linux player with real Steam and Proton can run P2.7-09 sooner;
P3-12 (`nxm://` links, once Nexus answers); P3-05 (the music player); P3-02 and P3-03 (browsing the game's data);
Phase 2.12's small comforts (P2.12-18 to P2.12-21); and the remaster track.

**Changed on 2026-11-15 (P2.10-01):** the owner found the window hard to follow for the players it is for, so 0.8.0
became *Makes sense*: a calmer window that shows what a player got, with pictures, and the guide. Conflicts from the
inside moved to 0.9.0 with the release candidate.

**Changed on 2026-12-02 (P2.6-87):** 0.6.x was folded into 0.7.0. Its fixes were all done, and `main` already held
0.7.0's work, so a 0.6.x couldn't ship apart from it. What players asked for on 0.6.0 joined 0.7.0 too.

**Changed on 2026-12-09 (P2.11-01):** the owner settled how the whole window will look, and made it a release of its own:
0.9.0 is the new window, and what was 0.9.0 became 0.10.0. So 1.0 ships with it, and P2.9-04's keyboard and Narrator
check runs on the window players will use.

**Changed on 2026-12-11 (P2.9-06):** the owner chose to keep moving without waiting for a playtest by players from outside
the project. Their runs are checked once, at 1.0 (Phase 2.9's exit gate), instead of before and after 0.8.0. Testers
are still asked for, and what they find is fixed in whichever release is being built.

**Changed on 2026-12-19 (P2.9-09 to P2.9-18):** the owner accepted access beyond the keyboard (bigger text, Windows'
contrast themes, messages that stay, Narrator hearing what changes) and comfort (the game running, saves backed up at
*Play*, the window remembering itself, room on the drive) for 0.10.0. She also chose updates in the window, like most
apps: [ADR-0035](adr/0035-opt-in-update-check.md)'s check (P3-06) is accepted, and installing the update from the window
(P2.9-18) follows its own ADR. Small comforts after 1.0 joined [Phase 2.12](#phase-212-yours-to-keep-proposed).
On 2026-12-20 she made bigger text, contrast themes, messages that stay and saves backed up at *Play* (P2.9-09 to
P2.9-11, P2.9-15) a promise on the roadmap page before their ADRs, which still decide how
([ADR-0047](adr/0047-a-roadmap-page-for-players.md), amended). Updating from the window stays an *if*.

**Proposed, for the owner (2026-12-02):** after 1.0, [Phase 2.12](#phase-212-yours-to-keep-proposed) adds your crest
and saved sets.

**No dates.** A release ships when it's done and checked on a real install. Testers from outside the project are
asked for from 0.7.0 on (P2.9-06), so they don't hold up 1.0.

---

## Phase 0: Foundation hardening (no new features)

**Status: complete.** Closed on 2026-09-29 with tag `v0.0.1` (PRs #1 to #65). The exit gate
below is met: see the *Phase 0 re-run* in [CURRENT_STATE_AUDIT.md](CURRENT_STATE_AUDIT.md).

**Goal:** make the existing code conform to the SDD so that everything after it is
built on solid ground. User-visible behavior stays the same, apart from the listed bug fixes.

| ID | Task | Closes audit items |
|---|---|---|
| P0-01 | Decide Open Decisions D-2 (name) and D-3 (`Dao` prefix). Mark ADRs 0002–0006 *Accepted*. | D8 |
| P0-02 | Fix the red test (reference a code constant). Introduce `DiagnosticCodes`. | C1 |
| P0-03 | Retarget to .NET 10. Add `Directory.Packages.props`, `.editorconfig`, `TreatWarningsAsErrors`, analyzers and StyleCop. Fix every resulting warning. | D1, D3, D6 |
| P0-04 | Add a CI workflow: format check, build, test and coverage gate. Add the PR template and the file-size check script. | D1 |
| P0-05 | Split the test project into `Core/Application/Infrastructure/Architecture/Cli` test projects. Add architecture tests for the dependency rules. *(They are expected to fail until P0-06/07 land; mark them `Skip` with the task ID.)* | D2 |
| P0-06 | Introduce `GamePaths`, `ByteSize`, `ProfileName` value objects, `Result<T>`/`Error`, and `JsonDefaults`. Remove the duplication. | B1, B2, B3, C7 |
| P0-07 | Move I/O out of Core and Application: add `IFileSystem` (System.IO.Abstractions), `TimeProvider`, `IProcessLauncher` and `IFileHasher`. Make models immutable. | A2, A3, D4 |
| P0-08 | Split `DaoDiagnosticsService` into `RunDiagnostics` + one `IDiagnosticRule` per check, each with tests. | A2 |
| P0-09 | Split the mod services into the `InspectModFolders` and `BuildModInventory` use cases. Surface read errors instead of swallowing them. | C3 |
| P0-10 | Turn `DaoLauncherService` into the `LaunchGame` use case. Remove the auto-save side effect. Launch arguments go into `ArgumentList`. Resolve the runtime via keyed services. | C5, C8 |
| P0-11 | Move `init` logic into the `CreateProfile` and related profile use cases. Each layer gets its own `DependencyInjection.cs`, bound through `DaoReworkOptions`. | A4, A5 |
| P0-12 | Rewrite the CLI on Spectre.Console.Cli: one command class per verb, renderers, and exit codes. `Program.cs` ≤ 40 lines. Wire up `profiles list`. | A1, A6, B4, C2, C4 |
| P0-13 | Persistence hardening: add `schemaVersion`, atomic writes, collision-free report names, and a v0 → v1 migrator for existing profiles. | C6, D5 |
| P0-14 | Fix the README (encoding, commands) and add `CHANGELOG.md`. Re-run the audit and record the results. | D7 |
| P0-15 | Contributor tooling: a dev container matching CI (SDK from `global.json`, PowerShell 7) and Dependabot for NuGet and Actions. *The dev container was removed on 2026-10-06: development happens on Windows, where the verify script reaches the game install.* | — |

**Exit gate:**
- [x] Every audit item is closed. The audit document is re-run and shows zero open High/Blocker items.
- [x] Architecture tests are enabled (no `Skip`) and green.
- [x] Core and Application coverage is at or above 80%, and CI is green on `main`. *(98.9% and 94.1%)*
- [x] No file > 300 lines anywhere in `src/`. *(largest: 130 lines)*
- [x] The CLI does everything it did before, verified manually against a real install. *(`scripts/verify-real-install.ps1` on every code task since P0-10)*

---

## Phase 1: Companion v1 (read-only tooling)

**Goal:** a genuinely useful tool that never modifies game or user files.

- P1-00 The GUI shell ([ADR-0010](adr/0010-gui-avalonia-in-phase-1.md)): `DAORework.App` on Avalonia with a profile page (folder pickers for install, executable and documents), a diagnostics page, a mods page and a launch action, all over the existing use cases. `DAORework.App.Tests` renders screens headlessly; screenshots go on the PR. Later Phase 1 features are surfaced in the GUI as they land.
- P1-01 Real install detection: Steam `libraryfolders.vdf` (any library drive), GOG registry, EA App registry, and a manual path. One `IInstallLocator` per source.
- P1-02 Detection of the documents path, including OneDrive-redirected Documents folders.
- P1-03 A full diagnostic rule set: DirectX/VC++ prerequisites, the 4 GB large-address-aware flag state (reported only), resolution/config sanity, save-folder health, and DLC presence.
- P1-04 Support bundle export: diagnostics + inventory + logs, with path redaction, as one zip.
- P1-05 Save-game backup (copy **out** of the saves folder only) with retention settings.
- P1-06 Version 0.1.0 release: a self-contained single-file publish of the App (and the CLI) in GitHub Releases.
- P1-07 Known-items catalog and detection rules ([ADR-0009](adr/0009-third-party-mods-and-tools.md) tier 1): the large-address-aware flag, DXVK presence and version, Qwinn's Fixpack, and known-incompatible combinations, reported by diagnostic rules from a catalog kept as data in the repository.

**Status: closed on 2026-09-29 with one gate item carried forward.** All tasks are done (P1-00 to P1-07, PRs #70
to #77) and released as `v0.1.0`. The owner decided to start Phase 2 while the real GOG and EA App runs (and a Steam
run with launch) stay open as an issue ([#5](https://github.com/arastella625/DAORework/issues/5)), because nobody on the
project has those copies. The record is [testing/phase-1-matrix.md](testing/phase-1-matrix.md).

**Exit gate:**
- [ ] It works on Steam, GOG and EA App installs (manual test matrix recorded in `docs/testing/`). *(Steam verified on a real install, and GOG on a player's GOG Galaxy install on 2026-11-15; EA App covered by fake-registry tests only. Carried forward as [#5](https://github.com/arastella625/DAORework/issues/5).)*
- [x] No write operation targets any path outside the app-data folder. *(Audited: every writer is rooted in `DaoReworkOptions`; the saves and the install are only read. Since P2.11-17
  (2026-12-22) one port writes the saves folder, only after a backup of what is there:
  [ADR-0068](adr/0068-putting-saves-back.md).)*
- [x] Every Phase 1 feature is reachable in the GUI.
- [x] The headless screenshot tests are green.

---

## Phase 2: Mod manager (first write operations)

**Status: complete.** Closed on 2026-10-06 and released as `v0.2.0`. All tasks are done (P2-01 to P2-08, in
PRs #82 to #93) and the exit gate is met (PR #102). Verified on a real Steam install; Phase 1's GOG and EA App runs
are still carried as [#5](https://github.com/arastella625/DAORework/issues/5).

**Goal:** safe mod activation. This is the first code that writes to user folders, so it holds the highest standard.

- P2-01 An ADR for the mod storage model (a staging folder managed by DAORework, with activation into `override`/`AddIns`). *Done: [ADR-0012](adr/0012-mod-storage-model.md), a library in app-data, copied into DAORework's own subfolders.*
- P2-02 Conflict scanner: file-level overlaps and load-order implications.
- P2-03 `ModActivationPlan`, a pure domain object with a dry-run renderer.
- P2-04 Backup/snapshot service (the memento) with verified restore.
- P2-05 An executor that applies the plan with a journal, so an interrupted operation is resumable or reversible.
- P2-06 `mods activate/deactivate/rollback` commands, which always show the plan and require confirmation.
- P2-07 Import of `.dazip` and override archives (reading the archive manifest only).
- P2-08 Managed fixes ([ADR-0009](adr/0009-third-party-mods-and-tools.md) tier 2): apply the large-address-aware flag and install user-supplied permissively licensed fixes such as DXVK through the same plan, backup and rollback path. Fetching files needs its own ADR first. *Done: [ADR-0013](adr/0013-managed-fixes-in-the-install-folder.md); `fixes apply laa` patches the exe in place after a backup, `fixes apply dxvk <release>` installs DXVK from a release the user supplies, no elevation.*

**Exit gate:** a fault-injection test suite kills the process at every step of apply
and proves it recovers to either the before-state or the after-state, never a mix. *Met: [ADR-0014](adr/0014-fault-injection-exit-gate.md), `DAORework.FaultInjection.Tests` kills the real CLI before every one of its writes in eight mod and fix changes and recovers each kill both ways.*

---

## Phase 2.5: Launch-ready mod manager

**Status: closed on 2026-10-31 with release `v0.3.0` and two gate items carried forward.** Its goal, the first
public release, was met: P2.5-01 to P2.5-07, P2.5-09 to P2.5-12 and P3-04 are done. The GOG and EA App runs and an
outside beta tester (P2.5-08, [#70](https://github.com/arastella625/DAORework/issues/70) and
[#5](https://github.com/arastella625/DAORework/issues/5)) are carried into [Phase 2.6](#phase-26-after-launch), and so
is everything added after 0.3.0 (P2.5-13 to P2.5-38), with their IDs unchanged. Added on 2026-10-28, ahead of Phase 3.

**Goal:** the first public release (Nexus Mods). A player who already mods by hand can switch to DAORework without
reinstalling anything and without opening a command line, and has a clear reason to stay.

**Why this phase exists:** 0.2.0 works, but its mod management and fixes are CLI-only, and a hand-built `override` or
`AddIns` folder cannot be brought under management ([ADR-0012](adr/0012-mod-storage-model.md): a file DAORework did
not place is never moved or deleted). Those two gaps are the reasons a player would not switch from the manual
workflow or an existing manager. The project is not announced publicly until they are closed, because a first
impression on Nexus is hard to undo. Phase 3's format work does not help a player switch, so it waits.

Task IDs use the `P2.5-` prefix (branch `feat/P2.5-02-adopt-scan`). P3-04 moves here with its ID unchanged.

- P2.5-01 An ADR for adopting hand-installed mods. It amends ADR-0012's ownership rule with one explicit exception:
  the user may hand a hand-placed mod over to DAORework. The ADR decides how a hand-placed mod is recognized (a
  registered add-in UID, an override subfolder, catalog fingerprints, a matching library import), what happens to
  the original files (moved under DAORework's ownership, never deleted without a backup), and what stays unmanaged
  when nothing matches. *Done: [ADR-0015](adr/0015-adopting-hand-installed-mods.md); add-ins, override subfolders and
  loose override files can be adopted, override files are moved into DAORework's folder, and official DLC never is.*
- P2.5-02 Adopt scan (read-only): list every hand-placed mod in `override` and `AddIns`, and say which ones can be
  adopted and why the others cannot. Shown on the Mods page and as `mods adopt --dry-run`. *Done: `mods adopt
  --dry-run` and the Installed by hand list on the Mods tab, each candidate with its catalog entry, the library mod it
  already is (by SHA-256) and a Vortex warning; official DLC is never offered.*
- P2.5-03 Adopt apply: import the adopted mod into the library from the files on disk and move it into
  DAORework's layout and deployment record, through the plan, backup and journal path. `mods rollback` undoes an
  adoption like any other change. The fault-injection suite ([ADR-0014](adr/0014-fault-injection-exit-gate.md))
  gains adoption scenarios. *Done: `mods adopt <id>...`, with the plan, a backup that records moves, and rollback;
  the fault-injection suite kills it before every write when adopting an add-in where it is, an override folder,
  the loose files, and two folders sharing a file name, and recovers each kill both ways. The window's Adopt action
  came with P3-04.*
- P2.5-04 `.7z` and `.rar` import. A permissively licensed extraction library, checked under
  [ADR-0009](adr/0009-third-party-mods-and-tools.md) and justified in the PR. The same path-escape refusal as `.zip`,
  with malformed and malicious archive tests. *Done: `mods import` reads `.7z` and `.rar` through SharpCompress (MIT);
  a path leaving the mod's folder, a damaged or truncated archive, a file that is no archive, and a zip renamed `.7z`
  are refused with nothing added to the library, and a solid archive is read front to back once.*
- P2.5-10 GUI themes ([ADR-0016](adr/0016-gui-themes.md)): the theme tokens and four dark themes, *Witch of the
  Wilds* by default with *Korcari*, *The Fade* and *Blood and Shadow* to choose from on a new Settings page, saved in
  `preferences.json`. The existing pages move onto the tokens, and the App tests check every theme's tokens and AA
  contrast. Lands before P3-04 and the GUI half of P2.5-03, so their pages are built themed rather than reskinned.
  P2.5-02's *Installed by hand* panel came first and moves onto the tokens with the existing pages.
  *Done: the four themes (#119), the shared look from the mocks (#121), every page on it (#126), the saved choice
  (#128) and the Settings page's theme picker.*
- P2.5-11 Custom looks ([ADR-0017](adr/0017-custom-looks.md)): a background picture of the user's own, tinted and
  veiled into the theme with a veil the app keeps high enough for readable text, an accent color of their choice,
  and a look per launch profile with an app-wide default. Built on P2.5-10.
  *Done: the color rules (#130), the look store and each profile's saved choice (#132), picture import (#133), a look
  shown in the window (#135), the Settings page's look editor (#137), and the picture controls and each profile's
  look on the Profile page.*
- P3-04 *(moved from Phase 3)* Mod management in the GUI: the library with drag-and-drop import, activate and
  deactivate with the plan preview and confirmation, `status`, rollback to a chosen backup, and recovery after an
  interrupted change. *Done: the Library on the Mods tab lists the library with each mod's antivirus verdict,
  program files and known-download check, and imports from a file, a folder or a drop
  ([screenshot](screenshots/p3-04/01-library.png)); each mod is activated or deactivated from it, with the plan
  shown first and applied only on *Apply* ([screenshot](screenshots/p3-04/02-activate-plan.png)); the Changes panel
  shows what is active, rolls back to a chosen backup once confirmed, and finishes or rolls back an interrupted change
  ([screenshot](screenshots/p3-04/03-changes-rollback.png)); and each mod installed by hand is adopted from the
  window with its plan first ([screenshot](screenshots/p3-04/04-adopt-plan.png)).*
- P2.5-05 Conflict and load-order view: per file, which mods ship it and which copy wins (the P2-02 scanner); reorder
  the mod profile's list and see the plan change before applying. *Done: the Load order panel on the Mods tab lists the
  active mods with Up and Down, and each file more than one of them ships with whose copy wins; moving a mod plans the
  new order at once, its conflicts and plan shown before Apply, and an order that changes no file says it makes no
  difference ([screenshot](screenshots/p2.5-05/01-load-order.png)).*
- P2.5-06 Managed fixes and save backups in the GUI: apply and remove the 4 GB patch and DXVK (picking the downloaded
  release), fix status including "Steam's Verify integrity undid this", and save backup and list with retention.
  *Done: the Fixes tab applies and removes the 4 GB patch and DXVK (from a release picked on disk) with the plan shown
  first ([screenshot](screenshots/p2.5-06/01-fixes-plan.png)), and lists each applied fix as in effect or undone
  outside DAORework, naming Steam's Verify integrity ([screenshot](screenshots/p2.5-06/02-fixes-undone.png)); the
  Saves tab already backs up and lists saves, keeping the newest ones; fix changes are rolled back to a chosen backup
  once confirmed, and an interrupted one finished or rolled back, on the same tab
  ([screenshot](screenshots/p2.5-06/03-fixes-rollback.png)).*
- P2.5-07 First-run flow: detect, diagnose, then a short list of suggested next steps, each with its button
  (`DAO_LAA_DISABLED` offers *Apply 4 GB patch*, a missing DXVK offers *Install DXVK*, unmanaged mods offer *Adopt*).
  Report-only diagnostics stay report-only: nothing is applied without the plan and confirmation. *Done: the first
  profile created is diagnosed at once, and every diagnosis ends in Next steps on the Profile tab; each button switches
  to the tab its plan or list is on and opens it, and nothing changes until it is applied there
  ([screenshot](screenshots/p2.5-07/01-next-steps.png)).*
- P2.5-12 Mod safety ([ADR-0018](adr/0018-mod-safety.md)): every file of a mod classed as data or program at
  import, programs (by extension or an `MZ` header) named in the library and never deployed by a plan or moved by an
  adoption; every mod scanned through the Windows antimalware interface before it enters the library, a detection
  blocking the import and an unavailable scanner shown as *not scanned*; known official downloads recognized by
  their SHA-256 in the catalog, a differing copy of a known mod warned about; DAORework's own releases checkable
  (signed when the owner chooses, ADR-0018 §4).
  *Done: programs are named and never deployed, a renamed one caught by its header, and every import and adoption
  is scanned through AMSI, and a download is compared with the catalog's known downloads. Every release carries a
  checksum and a build provenance attestation; the release workflow signs the executables when the owner sets
  signing up ([setup](release/code-signing.md)), which she has chosen not to for now.*
- P2.5-08 Closed beta and the platform matrix: a small group of testers outside the project, including at least one
  GOG and one EA App install, run a written script (detect, adopt, import, activate, conflict, rollback, fixes).
  Results go in `docs/testing/phase-2.5-matrix.md`; issue [#5](https://github.com/arastella625/DAORework/issues/5)
  closes here.
- P2.5-09 Release 0.3.0 and the launch kit: the release, a Nexus page written by the owner, screenshots from the
  headless tests, and the generative-AI tag chosen by Nexus's guidelines as they stand on upload day. The README
  says plainly how the project is built, including the AI assistance.
  *Done: 0.3.0 released on 2026-10-31 on [GitHub](https://github.com/arastella625/DAORework/releases/tag/v0.3.0)
  and [Nexus Mods](https://www.nexusmods.com/dragonage/mods/7083), with its build attestation, and its checksum on
  the [website](https://daorework.dilly-world.net/).*

**Not in this phase:** Nexus "Mod Manager Download" (`nxm://`) links and any other network access (SDD §12 and
ADR-0009 need an ADR first); hard links for large texture packs (ADR-0012 leaves that to its own ADR); any format
reader.

**Exit gate:**
- [x] Every `mods`, `fixes` and `saves` capability is reachable in the GUI. Normal use needs no command line.
  *(Library, activation, Changes, Load order, Installed by hand and Adopt on the Mods tab; the Fixes tab with its
  rollback and recovery; the Saves tab.)*
- [x] On the owner's real install, a hand-built mod setup (at least Qwinn's Ultimate DAO Fixpack, one other add-in
  and one multi-folder override mod) is adopted without reinstalling, and deactivating and rolling back leave it
  as it was. *(Steam, 2026-10-31, owner's report: [matrix](testing/phase-2.5-matrix.md).)*
- [x] The fault-injection suite covers adopt and is green. *(Four adoption scenarios beside Phase 2's eight.)*
- [ ] Steam, GOG and EA App each have a real run recorded in `docs/testing/phase-2.5-matrix.md`. No platform is
  carried forward. *Steam is recorded (2026-10-31), and GOG (2026-11-15, by a player from outside the project, on
  0.6.0). EA App is still open as [#5](https://github.com/arastella625/DAORework/issues/5): nobody has run it on a
  real EA App copy yet.*
- [ ] At least one beta tester who is not on the project completes adopt, import, activate and rollback in the GUI
  without the docs or help from the owner. *The owner decided on 2026-10-31 to release 0.3.0 without one, since
  nobody outside the project is available yet; the first public users take that role, and their reports are
  tracked as issues.*
- [x] The headless screenshot tests are green and cover every new page. *(Library, activation plan, Changes,
  adoption plan, load order, Fixes and its rollback, next steps.)*
- [x] On the owner's Windows machine, a zip holding the EICAR test file (made on the spot, never committed) is refused
  at import, and a mod with an `.exe` inside imports with the program named and is never deployed. *(2026-10-31,
  owner's report.)*

*Carried forward (owner, 2026-11-03): the two open items stay open in Phase 2.6's exit gate, as Phase 1's
platform item was carried into Phase 2.*

---

## Phase 2.6: After launch

**Status: in progress.** Releases `v0.3.1` to `v0.6.0` came from this work (see [CHANGELOG.md](../CHANGELOG.md)). Open:
P2.5-31's add-ins ([#116](https://github.com/arastella625/DAORework/issues/116)),
P2.6-44 and P2.6-50, and the two items carried from Phase 2.5's exit gate. Opened on 2026-11-03 for the work that had
been added to Phase 2.5 after 0.3.0.

**Scheduled on 2026-11-04 (P2.6-11):** the owner accepted ADR-0031, ADR-0033 and ADR-0034 and asked for work towards a
large next release without waiting for this phase's exit gate, whose open items need the owner or outside testers.
They are carried forward, as Phase 1's and Phase 2.5's were. Phases 2.8 and 2.7 and P3-10 and P3-11 start now, in that
order, after P2.5-31.

**Goal:** a player who switched to DAORework stays. What the owner and the first players find in real use is fixed
or smoothed: several mods at once, mods that touch the same files, a window organised around what a player does,
taking over from Vortex, and the code health SonarCloud reports.

**Task IDs:** the tasks added to Phase 2.5 after 0.3.0 move here with their IDs unchanged (P2.5-13 to P2.5-38),
as P3-04 moved into Phase 2.5. New tasks use the `P2.6-` prefix (branch `fix/P2.6-01-documents-anywhere`).

**Quality of life** *(added 2026-10-31, from the owner's own use after 0.3.0: adopting a real setup one mod at a time
is cumbersome)*. The command line already takes several mods at once (`mods adopt <id>...`, `mods activate
<id>...`) and the use cases plan them as one change; the window offers one mod at a time. These tasks bring the
window up to the command line. Each change still shows its plan first and is applied only on *Apply*.

- P2.5-13 Adopt several mods at once: each mod in *Installed by hand* gets a tick box, with *Select all*, and
  *Adopt selected* makes one plan for all of them, applied with one backup and undone by one rollback. Loose
  override files still need their name. *Done: tick boxes with Select all and Clear, and Adopt selected planning
  every ticked mod as one change ([screenshot](screenshots/p2.5-13/01-adopt-selected.png)).*
- P2.5-14 Activate and deactivate several Library mods at once: tick boxes in the Library, *Activate selected* and
  *Deactivate selected*, one plan for all of them. *Done: tick boxes with Select all and Clear, each choice planned
  as one change ([screenshot](screenshots/p2.5-14/01-activate-selected.png)).*
- P2.5-15 Import several downloads at once from *Import a mod* (dropping several already works), each scanned and
  checked as now, with one summary. *Done: the picker takes several files, imported in turn with one message.*
- P2.5-16 *Installed by hand* fills in by itself: the list is read when the Mods tab opens and after each change,
  instead of waiting for *Find mods installed by hand*. Finding still only reads. *Done: read when a profile is
  chosen and after every change; a profile without a documents folder shows an empty list, and the button is now
  Look again.*
- P2.5-17 The Mods tab in sections: *Library*, *Installed by hand* (with how many), *Load order*, *Changes* and
  *Folders*, instead of one long page with the folder figures first and *Installed by hand* last. Each plan shows
  in the section it was asked for. *Done: sections with Installed by hand counted, the Adopt next step opening it
  ([screenshot](screenshots/p2.5-17/01-sections.png)).*
- P2.5-18 Plans in the window name mods by their names, not their ids, open with a one-line summary (*copies 2
  files, moves 3*), and keep the file-by-file detail behind *Show details*. The command line's text is unchanged.
  *Done: in the Library, Installed by hand and Load order ([screenshot](screenshots/p2.5-18/01-plan-summary.png)).*
- P2.5-19 Each backup in *Changes* says what its change did (*Activated Eyes, Nails*, *Adopted 4 mods*), so the one
  to roll back to can be found without reading timestamps. *Done: on the Mods and Fixes tabs, worked out from what
  was active before and after each change, so older backups are labelled too
  ([screenshot](screenshots/p2.5-19/01-backup-labels.png)).*

**Mods that touch the same thing** *(added 2026-11-01, from the owner's question about combining
`chargenmorphcfg.xml`)*. Today a file two mods ship is reported once by name, and the last mod's copy wins. These
tasks combine what can safely be combined and say plainly what each remaining overlap means. The ones that need to
read the game's file formats wait for P3-01 (P3-07 to P3-09).

- P2.5-20 Combine `chargenmorphcfg.xml` from every active mod into one file DAORework owns, so every hair, head and
  colour mod shows in the character creator ([ADR-0025](adr/0025-combining-chargenmorphcfg.md)). *Done: combined in
  every plan (activate, deactivate, reorder, adopt), kept in the library under its hash, an unreadable copy named
  ([screenshot](screenshots/p2.5-20/01-combined.png)).*
- P2.5-21 Say what a shared file means, by its kind: textures and models (*one look wins*), `.gda` tables (*one
  mod's table changes are lost unless it extends the table (M2DA); look for a compatibility patch*), scripts (`.ncs`:
  *one mod's behaviour is lost*), talk tables (`.tlk`), archives (`.erf`: *their contents are not compared yet*), and
  `chargenmorphcfg.xml` (*combined*). In the plan's warnings, the Load order's shared files and the diagnostics.
  *Done in plans and the Load order (`SharedFileMeaning`); the diagnostics follow with P2.5-22, which brings the
  install folder's override into them.*
- P2.5-22 The install folder's override: read `<install>/packages/core/override`, where older guides put mods and
  which the game loads too. List what is there under *Installed by hand* as *in the install folder*, and include it
  in the shared-file warnings. Adopting from there needs ADR-0015 amended first. *Done: `InstallOverrideRule` in the
  diagnostics; *Found in your game* lists each folder and the loose files, tagged *in your game folder* as VOICE.md
  words it, with a filter chip and no *Manage*; and activation plans warn about a file of the same name
  ([screenshot](screenshots/p2.5-22/01-game-folder.png)).*
- P2.5-23 Add-ins against each other: show the active add-ins with their `Priority` from `AddIns.xml`, and warn when
  two add-ins ship a file with the same name. How the game ranks add-ins is checked on the owner's install first;
  DAORework changes no priority until it is. *Checked on 2026-11-15 ([#72](https://github.com/arastella625/DAORework/issues/72)):
  the lower Priority wins a shared file, and on a tie the entry listed first in `AddIns.xml`. Done: `AddInClashRule` in
  the diagnostics, comparing loose files and the names inside archives; `mods inspect` listing the add-ins in the
  game's order with their Priority; and on Mods, each add-in's row tagged with its Priority and whether it wins or
  loses a shared file, the files named below it, and an *Add-ins sharing files* chip
  ([screenshot](screenshots/p2.5-23/01-addin-priority.png)).*

**A workflow-first window** *(added 2026-11-01, from the owner's review of a clickable mock: six tabs instead of 11
places, plain words, mods told apart by how the game loads them, and a richer on-theme look;
[ADR-0026](adr/0026-workflow-first-layout.md))*. Each task is its own PR with screenshots; the command line is
unchanged.

- P2.5-24 The words: [VOICE.md](VOICE.md) applied to every view and message (*Turn on*, *Manage*, *Undo*, *Found in
  your game*, *Preview*), ids, codes and paths moved behind *Details*, success messages that fade, plurals and local
  times. No layout change. *Done: the new words on every button, tab and message, ids gone from rows and codes put
  after their messages, *1 file* and *2 files*, success messages that fade after a few seconds (what stands, such as
  a count or a verdict, stays), times like *Today, 18:05*, and one footer line in place of the repeated reassurance.
  A few notes the command line shares keep their wording until the CLI gets its own.*
- P2.5-25 Home, the first tab: ready to play or not, the readiness strip for add-ins, override mods and combined
  files, the last change with *Undo*, and at most three suggestions (P2.5-07's Next steps move here).
  *Done: Home opens first, says whether the game is ready (or offers *Check the game*), shows add-ins, override mods
  and combined files with what is on and any overlap, the newest change from Mods or Fixes with *Undo* (asked on its
  History, confirmed there), and *Worth a look* ([screenshot](screenshots/p2.5-25/01-home.png)).*
- P2.5-26 Mods as one list: an on/off switch per mod, the three cards that filter it, *Found in your game* in the
  same list with *Manage*, *Arrange* for the load order, and Combined files listing each shared file as combined,
  one wins, or needs a patch (P2.5-21's meanings). Agreed with the P2.5-21 to P2.5-23 work before it starts.
  *Done: Library, Found in your game and Arrange are one page under the three kind cards, with All, On, Off and Found
  chips, *Arrange* as a toggle, and Combined files listing each merged file and each file one mod wins
  ([screenshot](screenshots/p2.5-26/01-mods-one-page.png)); the Mods tab keeps History and Folders as sections until
  P2.5-27. The on/off switches come with P2.5-28's templates; P2.5-22's install-folder mods and P2.5-23's add-in
  priority land in this page as a tag and a filter (owner, 2026-11-01).*
- P2.5-27 History and Settings: every change from Mods and Fixes in one timeline with *Undo*; the profile's folders,
  the look and Troubleshooting (diagnostics and the support bundle) move into Settings.
  *Done: the window has six tabs and no tab inside another; History holds the mod and fix changes with *Undo to here*
  ([screenshot](screenshots/p2.5-27/01-history.png)); Settings holds the look, then *Game folders* (the Profile tab)
  and *Troubleshooting* (diagnostics, the support bundle and the mod folders), closed until opened, and Home's buttons
  open them ([screenshot](screenshots/p2.5-27/02-settings-troubleshooting.png)). The changes are two lists, Mods then
  Fixes; one timeline mixing both waits for a reason to merge them.*
- P2.5-28 The gilded-tome style: button, frame, switch and seal templates from tokens, Kenney's *Fantasy UI Borders*
  (CC0) as tinted masks, and the screenshots for the README, the Nexus page and the website retaken.
  *Done: gold-edged buttons with Cinzel labels and inner rules, cards with a double rule and filigree in every corner,
  gem on/off switches, readiness seals, a sunburst behind *Ready to play*, and Kenney's border (CC0) around Home's cards,
  all drawn from the theme's tokens, with no ornaments in Korcari ([Home](screenshots/p2.5-28/01-home.png),
  [Mods](screenshots/p2.5-28/02-mods-switches.png)); the README's and the website's screenshots are retaken, the website saying the pictures
  show the next release. The Nexus page's are retaken with that release, so they show what can be downloaded.*

**Taking over from Vortex** *(added 2026-11-03, [ADR-0028](adr/0028-taking-over-from-vortex.md))*.

- P2.5-29 Taking over from Vortex: an ADR and a real check. Players who installed with Vortex switch without finding
  their downloads again, and Vortex is never left half-managing the game.
  *Done: [ADR-0028](adr/0028-taking-over-from-vortex.md) is accepted. The owner chose a guided handover (DAORework
  copies, the player purges in Vortex, DAORework turns the copies on) for mods Vortex still manages.
  `scripts/check-vortex.ps1` finds the game, its documents folder and Vortex's staging folder on any drive. On the
  owner's PC it found 70 Vortex mods left behind: the documents folder had moved to `D:` and the staging folder was
  empty, so Vortex can no longer reach them. The live handover's add-in details wait on a PC where Vortex has deployed
  a `.dazip`.*
- P2.5-30 Read Vortex's record: *Found in your game* names the mods Vortex placed, tagged *Placed by Vortex*, in
  place of one warning per folder; the ones Vortex left behind can be managed.
  *Done: each Vortex mod is the files its record lists that are still in `override`, wherever they sit, named without
  its Nexus id and version, and its files leave the folder and loose-file entries. A mod Vortex can no longer reach
  offers *Manage*; one it still manages does not, and `mods adopt` refuses it (`DAO_MOD_ADOPT_VORTEX_MANAGES`). A
  record that can't be read keeps today's warning. `mods adopt --dry-run` lists them as `vortex:<name>`
  ([screenshot](screenshots/p2.5-30/01-vortex-mods.png)).*
- P2.5-31 The handover (ADR-0028 §3 and §4): the *Move from Vortex* card on the Mods page and `mods vortex copy`;
  the copies, a check that the purge is done, one preview to turn them on in Vortex's order, and Home's suggestion
  when Vortex deploys again. *Done for override mods ([screenshot](screenshots/p2.5-31/01-card.png)), with the DLC
  repair and a fault-injection test for the copy; add-ins Vortex placed wait on a real `.dazip` deployment (ADR-0028 §6).
  Run only on simulated records so far.*

**SonarCloud's first findings** *(added 2026-11-02, from the first analyses after
[ADR-0027](adr/0027-sonarcloud-analysis-in-ci.md); 113 open findings and a red, report-only quality gate)*. Each task
is one issue and one PR. The analyzers and ENGINEERING_STANDARDS stay the authority: a finding is fixed when it is
right and marked in SonarCloud, with the reason, when it is not. Making the gate blocking is a later, separate
decision.

- P2.5-32 Pin the workflow dependencies: `azure/login` and `Azure/artifact-signing-action` in `release.yml` to full
  commit SHAs with the version in a comment, as the Nexus upload action already is (`githubactions:S7637`), and
  `dotnet-sonarscanner` to an exact version in `ci.yml` (ADR-0027's follow-up). *Done
  ([#64](https://github.com/arastella625/DAORework/pull/64)): `azure/login` at v3.1.0's commit, the signing action at
  v2.0.0's, and the scanner at 12.0.0.*
- P2.5-33 Open zip entries asynchronously (`OpenAsync`) in `FixSourceReader`, `ZipSaveBackupStore` and
  `ZipSupportBundleWriter` (`csharpsquid:S6966`). A refactor: no behavior changes. *Done
  ([#67](https://github.com/arastella625/DAORework/pull/67)), every test unchanged.*
- P2.5-34 `scripts/verify-real-install.ps1`: put `$null` on the left of its two comparisons (`powershelldre:S8641`),
  so a comparison against an array cannot filter instead of compare. *Done
  ([#68](https://github.com/arastella625/DAORework/pull/68)); both checks pass on the owner's install (2026-11-03).*
- P2.5-35 Source-generated code where it costs nothing: `GeneratedRegex` in `DiagnosticCodesTests` (`SYSLIB1045`).
  The AMSI calls in `AmsiNativeMethods` keep `DllImport`, with `SYSLIB1054` suppressed and the reason given:
  `LibraryImport` needs `AllowUnsafeBlocks`, which Infrastructure keeps off, and without trimming or AOT it gains
  nothing (owner, 2026-11-03). It is reconsidered if the app is ever trimmed or compiled ahead of time.
  *Done ([#79](https://github.com/arastella625/DAORework/pull/79)).*
- P2.5-36 The Nexus cover page (`docs/release/nexus/cover.html`) gets a `<title>` and `lang`. *Done
  ([#66](https://github.com/arastella625/DAORework/pull/66)); the cover's screenshot is byte-for-byte the same.*
- P2.5-37 The collection-expression hints (about 85, mostly `IDE0305` and `IDE0028`, set to *suggestion* in
  `.editorconfig`): either raise them to *warning* and apply them in one refactor PR, or keep them as suggestions and
  stop SonarCloud reporting them. *The owner chose on 2026-11-04 to keep them as suggestions. Done: the scanner no longer
  imports Roslyn's findings (`sonar.cs.roslyn.ignoreIssues`), since warnings already fail the build.*
- P2.5-38 Mark the findings that are wrong, in SonarCloud, with the reason: `LookColor`'s exact comparisons
  (`csharpsquid:S1244`; `max` is always exactly one of r, g and b) and `GrainTexture`'s seeded `Random`
  (`csharpsquid:S2245`; seeded on purpose so the screenshots stay the same). No code changes. *Done in `ci.yml`
  rather than by hand in SonarCloud: the scanner ignores those two rules for those two files, with the reasons
  beside them, so the decision is reviewed with the code.*

**Found on the owner's PC** *(added 2026-11-03, from `scripts/verify-real-install.ps1` run for P2.5-34)*.

- P2.6-01 Find the documents folder wherever it is ([#74](https://github.com/arastella625/DAORework/issues/74)):
  `detect` looks only in the Documents folder Windows reports and its OneDrive copy, and misses the owner's, which
  is on `D:`. It also reads the folders the profiles name and searches the drives, as `scripts/check-vortex.ps1`
  does, and the user can still name it. The verify script finds it the same way.
  *Done ([#101](https://github.com/arastella625/DAORework/pull/101), [ADR-0032](adr/0032-finding-the-documents-folder.md)).*
- P2.6-02 The tests pass on Windows ([#75](https://github.com/arastella625/DAORework/issues/75)): Cli, Infrastructure
  and App tests fail on the owner's PC while CI (Linux) is green on the same commit. First, find which tests fail
  and why. *Done ([#95](https://github.com/arastella625/DAORework/pull/95)).*

**Review setup** *(added 2026-11-03, from a `/ponytail-review` of PRs #76 and #78)*.

- P2.6-03 The PR guard holds up ([#80](https://github.com/arastella625/DAORework/issues/80)): `pr-guard.yml` labels a
  PR from its full file list, not the first 100 files, and clears `needs-maintainer-review` when a maintainer releases
  the PR. CODEOWNERS also owns `Directory.Build.props` and every `.csproj`, since `VersionOverride` lets a project
  change a package version. *Done ([#83](https://github.com/arastella625/DAORework/pull/83)).*
- P2.6-04 CI starts again ([#84](https://github.com/arastella625/DAORework/issues/84)): from 2026-11-03 every run
  ended in `startup_failure` after a change to the repository's Actions settings, fixed there by the owner. The
  SHA-pin setting was not the cause, but `ci.yml` and `release.yml` now pin GitHub's own actions to commit SHAs too.
  *Done ([#83](https://github.com/arastella625/DAORework/pull/83), [#85](https://github.com/arastella625/DAORework/pull/85)).*

**Releasing on Nexus** *(added 2026-11-04: Nexus holds every upload for a manual check, as it did 0.3.1 and 0.4.0)*.

- P2.6-06 Say it up front ([#86](https://github.com/arastella625/DAORework/issues/86)): the README, the website and
  the Nexus description say a new version may be held on Nexus for a day or two, and that the same zip is on GitHub
  straight away. `docs/release/nexus-upload.md` says what to do after each upload, including reporting a false
  positive to the antivirus engine Nexus names. *Done ([#89](https://github.com/arastella625/DAORework/pull/89)).*
- P2.6-07 Fewer flags, quicker reviews ([#87](https://github.com/arastella625/DAORework/issues/87)): the release no
  longer compresses the single-file executables, which antivirus heuristics treat like packed programs, and each
  release run writes the filled-in review request to Nexus into its summary. A VirusTotal scan in CI waits until
  these two have been tried on a few releases. *Done ([#90](https://github.com/arastella625/DAORework/pull/90)).*
- P2.6-08 The Nexus page's text from the repository ([#91](https://github.com/arastella625/DAORework/issues/91),
  [ADR-0030](adr/0030-nexus-page-text-from-the-repository.md)): a workflow sends `docs/release/nexus/summary.txt`
  and `description.bbcode` to Nexus when they change on `main`, so the owner no longer pastes them. The gallery, the
  name, permissions and the category stay manual. The description gains P2.6-06's note about Nexus's manual check.
  *Done ([#93](https://github.com/arastella625/DAORework/pull/93), [#94](https://github.com/arastella625/DAORework/pull/94)).*
- P2.6-80 When Nexus doesn't answer ([#238](https://github.com/arastella625/DAORework/issues/238)): emails to
  support went unanswered while uploads stayed held, so `docs/release/nexus-upload.md` says what to do next, in order:
  scan the zip on VirusTotal ourselves and report each false positive, reply on the same email, message a moderator on
  the site, then post in the forums' *Site Support*. Each upload's wait is noted on the issue. The page's AI-use
  disclosure, which Nexus requires of existing mods from 2027-01-02, is set by hand like the category.
- P2.6-10 The real-install check knows Steam starts the game ([#99](https://github.com/arastella625/DAORework/issues/99),
  [ADR-0022](adr/0022-launching-steam-installs-through-steam.md)): `verify-real-install.ps1` still wanted a process
  id, so a Steam install failed two launch checks on the owner's run of 2026-11-03 although the game started. The
  launch check accepts either success message, and the official launcher check is skipped on a Steam install, where
  the launch target does not apply. GOG and EA App installs keep it. *Done ([#100](https://github.com/arastella625/DAORework/pull/100)).*
- P2.6-11 Schedule the next release: this roadmap brought up to date, and ADR-0031, ADR-0033 and ADR-0034 accepted, as
  the owner decided on 2026-11-04.
- P2.6-12 Release 0.5.0: the version, the changelog's section, the audit re-run and this roadmap. The tag is the
  owner's, after the hand checks. Phases 2.6, 2.7 and 2.8 stay open: 0.5.0 carries what is done of each.
- P2.6-72 Release 0.6.0: the version, the changelog's section, the audit re-run, the README and its pictures, and this
  roadmap, with ADR-0044 and ADR-0045 accepted by the owner on 2026-11-10. The tag is the owner's, after the hand checks
  in [the release notes' draft](release/0.6.0-draft.md). 0.6.0 carries nothing new from Phases 2.7 and 2.8.

**A real library** *(added 2026-11-04, from the owner's first run of 0.5.0 on about 70 mods moved over from Vortex: a
preview of 63 mods was one paragraph of names and hundreds of warnings, with what stopped it last. Screen tests had two
made-up mods, which is how it got through.)*

- P2.6-13 A preview reads in one screen: what stops it first, each cause once with what to do, *Leave out* for the mods
  behind it, warnings grouped by the mods involved, and files that mean nothing to the game left out of the warnings.
  `RealScaleLibrary` (70 mods, 8,000 files) guards it, and window changes are checked against it from now on
  ([REVIEWING.md](REVIEWING.md)). *Done ([blocked](screenshots/p2.6-13/01-blocked.png), [ready](screenshots/p2.6-13/02-ready.png)).*

- P2.6-14 Only mod files reach the game ([ADR-0036](adr/0036-only-mod-files-reach-the-game.md)): Vortex's
  markers, Mac leftovers and documents stay in the library and are never deployed, and a folder of nothing else isn't
  offered as a mod.

- P2.6-15 The library reads clean: names read as words, `loose` reads *Loose files*, a mod with nothing for the game
  isn't listed, and *Combined files* counts shared files, not only merged ones.

- P2.6-16 *Combined files* and History at real scale: past 30 files, one row for each set of mods, not each file;
  History counts the mods on instead of naming 66. `RealScaleScreensTests` renders every main screen.

- P2.6-18 Copies of a mod ([#146](https://github.com/arastella625/DAORework/issues/146)): add-ins with one UID and
  mods with the same files are noticed, each says so, and *Select all* picks one. Removing a copy from the library is
  a separate decision: the library has no way to remove a mod yet (since P2.6-40 and P2.6-81 it has).

- P2.6-19 Arrange moves a mod far in one step ([#144](https://github.com/arastella625/DAORework/issues/144)): *To top*
  and *To bottom*, each with one preview. Dragging a mod to a place in the middle waits for the design pass's answer.

- P2.6-20 A preview warns only when it matters: a file in the override folder that DAORework doesn't manage is compared
  with the mod's, and one with the same content isn't mentioned; only mods the change adds are. On the owner's library
  all 551 files warned about were the same as Vortex's copies. ADR-0012 is amended.

- P2.6-21 *Manage* shows who wins: mods with different files of the same name are listed by set, each with *Swap*,
  which plans again in the new order (ADR-0015's "the user can reorder before confirming"). On the owner's library
  all 46 such files were in different folders, so Vortex's record can't settle them.

- P2.6-22 A big change says how far it has got: *Apply* and *Undo* show a banner across the window, which locks until they
  end. The owner's 7 GB change took two minutes with the window looking idle, and starting another reported that the
  first `did not finish`.

- P2.6-23 *Manage* clears leftovers: a mod already on no longer stops *Manage*. The copies found in the game are deleted
  with a backup, as ADR-0015 now says. Turning mods on before managing them left the owner with two copies of each.

**One path through the window** *(added 2026-11-05, from the owner's first real run; [WORKFLOWS.md](WORKFLOWS.md))*.

- P2.6-24 Map the workflows: the five journeys, where each breaks, and [ADR-0037](adr/0037-a-mod-is-one-thing.md).
- P2.6-25 *Turn on* takes over what is in the game: identical files are moved, not copied.
- P2.6-26 One list: a mod in the Library and the game shows once. *In part:* the two panels stay, and copies of a mod are still separate rows until a copy can be removed.
- P2.6-27 One next step, worked out from where the player is.
- P2.6-28 Today's small fixes: the copies note names the other copy, and *Finish* shows the progress banner.
- P2.6-29 One-line rows that expand in place ([ADR-0038](adr/0038-rows-a-sheet-and-drag.md)).
- P2.6-30 Search and sort, and *Select all* ticks only what is shown.
- P2.6-31 Previews in one sheet under the list, replacing the scroll-into-view fixes.
- P2.6-32 A quieter preview, and *Worth a look* no longer repeats the next step.
- P2.6-34 From a review of the stack: a search no longer changes Home's counts, and an unfinished fix is a next step.
- P2.6-35 Drag in *Arrange*, with one preview for the whole move.
- P2.6-36 First steps: a short path on the next-step card, gone once a mod is on.
- P2.6-37 After the run: WORKFLOWS.md brought up to date, the new words in VOICE.md, and draft release notes.
- P2.6-33 Conflict marks on rows: *wins*, *loses*, *wins and loses*. Not on `.erf` contents, where the winner isn't known.
- P2.6-38 Decide how to look before adding, keep one copy and combine more files ([ADR-0039](adr/0039-look-first-and-keep-one-copy.md), [ADR-0040](adr/0040-combining-more-than-one-file.md)).
- P2.6-39 Look before adding: a download that looks already held offers *Manage it* or *Add anyway* first.
- P2.6-40 Keep one copy: *Keep this one* removes a mod's other copies from the Library, with a preview.
- P2.6-43 *Manage* gets past a mod it meets twice: a leftover of a mod that is on, or one mod found in two places, is one mod.
- P2.6-51 From the review of #156 to #169: an emptied name no longer stops *Take them over*, and only the left button drags.
- P2.6-52 Readmes aren't mods: on the owner's library 26 of 88 entries held only readmes, PDFs, `.DS_Store` or `Thumbs.db`, each a copy of what its full mod holds. *Take them over* no longer makes them, and those there count as part of the mod of their name.
- P2.6-60 Removed copies go to the Recycle Bin, as the owner chose from the OpenTS3 design's "nothing is ever lost" (ADR-0039).
- P2.6-41 Count the differing files by kind on a real library, which sets the order of P3-01, P3-08 and combining (ADR-0040). *Done: of 50 names that differ, 44 are textures, 3 scripts, 2 materials and 1 a cutscene, with no tables. Choosing who wins for each file comes first, and tables wait.*
- P2.6-42 Keep one of each: every set of copies cleared from one preview, parts of mods included, offered as the next step, with each pick changeable and nothing lost unless the player picks ([ADR-0039](adr/0039-look-first-and-keep-one-copy.md)).

**When something goes wrong** *(added 2026-11-06, the owner's focus on less technical players)*. A problem should come
with a diagnosis and a way forward, not leave a player stuck. The owner saw a raw error stop a batch of 54 mods.

- P2.6-53 Skip what fails: a batch goes on without the mod that fails and says which and why, and no exception's text reaches the window.
- P2.6-54 Rank the problems: shared files are counted and ordered by what can go wrong, a file inside an archive says what to do, and `alistair_main.dlg` reads as Alistair's conversation.
- P2.6-55 Mods that contain each other: a mod whose files are all in a bigger one says so and offers to keep that one, looking inside `.erf` files ([ADR-0041](adr/0041-mods-inside-mods.md)).
- P2.6-56 Find the problem mod: half the mods go off each round, the player plays and answers, until one is left, about 8 rounds for 137 mods. Every step is a preview with Undo, and everything goes back ([ADR-0042](adr/0042-finding-the-problem-mod.md)).
- P2.6-57 What changed: each *Play* records the exact mods, and the window says what's new since the last game with other mods, with *Go back to those mods* ([ADR-0043](adr/0043-last-known-good.md)).
- P2.6-61 Nothing says all is well before it's known: until the files mods share have been read, the cards say *Checking*, not *Ready*, and *Combined files* doesn't say none are shared. On the owner's library that read took up to 95 seconds, and the window said *Everything is in place* over 41 files that could break quests.
- P2.6-62 One window at a time: a second copy says *DAORework is already open* and closes ([ADR-0044](adr/0044-one-window-at-a-time.md)).
- P2.6-63 *Find the problem mod* within reach: it was only behind the *Combined files* card, which can say *None needed*. Home and the Mods tab now have a button for it.
- P2.6-64 A download that couldn't be added stays in *New downloads* ([#181](https://github.com/arastella625/DAORework/issues/181)).
- P2.6-65 *Combined files* says each thing once: the owner's 41 rows that could break quests were nearly all one pair of mods. Files inside archives with the same mods and risk are one row, and the card counts what the list shows, where it said 46 over a list of 116.
- P2.6-66 Previews say what this change does: warnings only about conflicts it has a hand in, and *Show details* names the mods going on and off.
- P2.6-67 Backups reuse the Library: a file DAORework placed that the Library still holds isn't copied, and a restore checks every such file before it changes anything ([ADR-0045](adr/0045-backups-reuse-the-library.md)). The owner's backups had reached 22.6 GB, 7.4 GB of it from one round of *Find the problem mod*.
- P2.6-68 Coming back to the window doesn't move the page: it scrolled to the control that had focus, and on the owner's PC the click that brought the window back landed on something else. Pages scroll to focus only for Tab and arrow keys.
- P2.6-69 *Find the problem mod* waits when the mods on aren't the round's, such as after an *Undo* in History, and offers to put the round's mods back.
- P2.6-70 History leaves out changes that were undone, as rollback already reads them, where an undone round read *Changed no mods*.
- P2.6-71 A download held back by *Look before adding* stays in *New downloads* until the player answers ([#189](https://github.com/arastella625/DAORework/issues/189)): *Cancel*, or an *Add anyway* that fails, leaves it there to try again, and *Manage it* or an *Add anyway* that works lets it go.
- P2.6-75 Mods that never reach the game: the game reads only the documents folder in Windows' Documents, and on 2026-11-10 the owner's profile named a copy on `D:` while the game read and remade the one on `C:`. When a profile names another folder and the game's exists, Home says so first, naming both, and opens *Game folders*. A junction or link counts as the folder it points at, and nothing is moved ([ADR-0046](adr/0046-the-game-reads-one-documents-folder.md)). *Done ([Home](screenshots/p2.6-75/01-home.png)).*
- P2.6-76 Nothing on Home says all is well while the game reads another folder: with ADR-0046's warning, the readiness card read *Ready to play* and the strip *Everything is in place*. They now say *Ready to play, without your mods* and *Almost there*, found on scratch data on 2026-11-10.
- P2.6-77 *Undo* that needs a removed copy reads plainly: it said "Couldn't undo it: This can't be undone" and asked for a `.mod.json` by no name. It now names the mod, and the two items to put back from the Recycle Bin by the names they have there.
- P2.6-78 One answer to "is this the same folder?" ([#205](https://github.com/arastella625/DAORework/issues/205)): `SameFolder` follows junctions and symbolic links for both documents rules, which had their own comparisons. The OneDrive rule no longer says a folder is *somewhere else* when the profile reaches it through a link, which it could for a profile not yet saved. A relative path is compared as written. *Done (#213).*
- P2.6-79 An install folder's override that can't be read is reported, not a stop ([#107](https://github.com/arastella625/DAORework/issues/107)): `InstallOverrideRule` read the folder itself, so a folder without permission threw out of the whole game check. It now reads through `ReadInstallOverride`, as the Mods page does, and says `DAO_INSTALL_OVERRIDE_UNREADABLE`. *Done (#214).*
**Asked for on 0.6.0** *(added 2026-12-01, from comments on the Nexus page:
[#265](https://github.com/arastella625/DAORework/issues/265), [#266](https://github.com/arastella625/DAORework/issues/266))*.

- P2.6-81 Remove a mod from the Library ([#265](https://github.com/arastella625/DAORework/issues/265)): players on 0.6.0 had no way to, and deleting its folders by hand leaves records that name it. Each mod's details offer *Remove from Library*, with a preview that turns the mod off first when it is on, then sends it to the Recycle Bin as *Keep this one* does ([ADR-0039](adr/0039-look-first-and-keep-one-copy.md) is extended). *Done ([the preview](screenshots/p2.6-81/01-remove-from-library.png), [at real scale](screenshots/p2.6-81/02-real-scale.png)).*
- P2.6-82 `mods remove <MOD_ID>...` for the command line, with the same preview, `--dry-run` and `--yes` ([#265](https://github.com/arastella625/DAORework/issues/265)). *Done.*
- P2.6-83 Options inside a mod ([#266](https://github.com/arastella625/DAORework/issues/266), [ADR-0053](adr/0053-options-inside-a-mod.md)): a file name in more than one folder of one mod is a choice, and the mod's page says how many options it has, naming each choice when there are several. *Done ([the note](screenshots/p2.6-83/01-options-note.png), [at real scale](screenshots/p2.6-83/02-real-scale.png)).*
- P2.6-84 Pick when turning on: the *Turn on* preview asks for each choice, *Apply* waits for every pick, and the picks are kept with what is on in that profile. A mod already on keeps what it has. *Done ([the preview](screenshots/p2.6-84/01-pick-options.png), [at real scale](screenshots/p2.6-84/02-real-scale.png)). `mods activate` refuses such a mod and names its options until P2.6-86.*
- P2.6-85 Change a pick later, from the mod's page, with a preview. *Done: *Change options* on the row of a mod that is on and has options opens the preview with what it has now; *Apply* waits for another pick and swaps only the copies that change ([the button](screenshots/p2.6-85/01-change-options-button.png), [the preview](screenshots/p2.6-85/02-change-options.png), [at real scale](screenshots/p2.6-85/03-real-scale.png)).*
- P2.6-86 `mods activate --option` for the command line. *Done: `--option CHOICE=OPTION`, or `MOD_ID:CHOICE=OPTION` when two mods share a choice's name, once for each choice. Naming a mod that is already on with another option swaps its copy, so the command line can change a pick too.*
- P2.6-87 Catch the docs up after the 0.6.0 requests: the changelog's *Unreleased*, the README, this roadmap's open
  lists, and the roadmap page, where 0.6.x joins 0.7.0 and the release being built says so (ADR-0047 gains *Being
  built*). The PR checklist asks for the changelog, as the Definition of Done does. *Done.*

**Found in review** *(added 2026-12-07, from the security review of P2.10-04)*.

- P2.6-88 A `.dazip`'s `Manifest.xml` with a DOCTYPE is refused, when the mod is added and when it is turned on, so its
  entities can't grow in memory or reach `AddIns.xml` ([#279](https://github.com/arastella625/DAORework/issues/279),
  [ADR-0018](adr/0018-mod-safety.md)). A mod's XML is read one way, `ModXml`. *Done.*

**Feeling quick** *(added 2026-11-06, the owner's wish, from clearing copies on a messy real library)*. Buttons don't
always highlight, and during a wait it isn't clear whether to wait or press again. Measured on `RealScaleLibrary` (138 mods,
made-up files, no real disk, so a real library is slower):

| What | Time on the window's thread | Note |
| --- | --- | --- |
| Reading the Library again | about 0.8 s | 9,730 changes to the list on screen, where about 138 would do, and 278 next-step changes |
| Reading *Found in your game* again | about 0.5 s | |
| One search keystroke | about 0.35 s | Nearly all of it is laying out every row |
| Planning one mod | about 0.25 s | |

After every change the window reads all of it again in turn, so it is stuck for at least 1.5 seconds. Highlights can't
change while that thread is busy. A button is also disabled while its command runs, so it doesn't highlight then either,
and no view shows `IsBusy`, so nothing says work is going on. Only three things in the window run off its thread.

Each stage is worth having alone, and they go in this order, so the wait is explained before it is shortened:

- P2.6-44 Measure: limits on the work a reload does, checked on `RealScaleLibrary` (counts, since times vary from one
  machine to another), and in the log how long each step took and how long the window was held, so a real run can be
  compared. The owner's messy library is the real check.
- P2.6-45 Always say what's happening: the window's footer says what it is working on, whichever tab is open. A disabled
  button looks disabled, and hover shows on every button in every theme.
- P2.6-46 Stop repeating work: the list and the next step update once for a reload, not once for each mod. *Done: 9,730
  list changes became 1. *Found in your game* went from about 0.5 s to 0.13 s and planning one mod from 0.25 s to 0.12 s, but
  reading the Library only from about 0.8 s to 0.6 s and search not at all. Laying out every row is the real cost, so
  P2.6-49 matters more than this list first suggested, and should come next.*
- P2.6-47 Read once: a change refreshes the panels from one reading of the Library, instead of each reading it again.
  *Done ([ADR-0059](adr/0059-one-reading-of-the-library.md)): turning one mod on read the whole Library 5 times and now reads it
  twice, once for the backup and once for every panel; picking a profile went from 4 reads to 1. The documents folder is
  still read by more than one panel.*
- P2.6-48 Keep the window free: reading, comparing and planning run off the window's thread. *Done
  ([ADR-0061](adr/0061-the-windows-thread-only-shows.md)): every view model runs its use cases off the window's thread, and
  changes too. Picking a profile, and planning, applying and refreshing after turning a mod on, reach no file on it at real
  scale; before, about 60 places in 35 view models did. The Mods tab's refreshes run one at a time, so the latest shows.
  Comparing done inside a view model, such as finding copies, still runs on the window's thread.*
- P2.6-49 Long lists: only the rows on screen are built, and a row is kept when its mod hasn't changed, so search and
  scrolling don't depend on how many mods there are. *Done for your mods' list: a search keystroke went from about 0.35 s to
  0.03 s, and reading an unchanged Library from about 0.6 s to 0.17 s. The owner tried both on a real library: scrolling is fine, though
  the scrollbar doesn't take the mouse for a moment, and the Tab key works.
  *Found in your game* and *Arrange* still build every row: *Arrange*'s drag needs each row to exist, so it needs its own look.*
- P2.6-50 Less disk work: don't hash a file again when its size and time haven't changed, and let a swap move files instead
  of copying and backing them up (ADR-0039's known cost). A saved hash can be wrong, so this needs its own ADR first.
  *Hashing done ([ADR-0062](adr/0062-a-files-hash-is-remembered.md)): reading and planning hash a file again only when its
  size or time changed, and only once it has settled; a change reads every file its plan relied on again before it
  starts, and every write still hashes fresh. At real scale, picking a profile again and planning one mod each read
  none of the 258 files they used to, and picking a profile after turning that mod on read only the 63 files the change
  had just written. A swap still copies and backs up.*
  *Kept between starts too (2026-12-22, the owner's yes): each start read all 6,437 files on in the owner's game, 7.8 GB,
  and took 3 min 47 s. Now only the first start does.*

**Done when:** with 140 mods, a press shows a response within 0.1 s, the window's thread is never held for over 0.2 s, and
a search keystroke takes under 0.05 s, on `RealScaleLibrary` and on the owner's library.

**A clean build** *(added 2026-11-10, from the 0.6.0 audit)*.

- P2.6-73 No build warnings: `ProblemSearchPanel.axaml` used `TextBox.Watermark`, which Avalonia 12 marks obsolete
  (AVLN5001), and `TreatWarningsAsErrors` doesn't cover XAML warnings. It uses `PlaceholderText` now.
- P2.6-74 The real-install check passes again: `verify-mod-changes.ps1`'s test add-in held only `verify.txt`, which
  ADR-0036 keeps out of the game, so two checks failed on every run since P2.6-14. It holds a `.dds` now.

**Keeping the tests honest on Windows** *(added 2026-11-05, from P2.6-02)*.

- P2.6-09 Run the tests on Windows in CI: `ci.yml` runs them on Linux only, which is how P2.6-02's failures reached
  `main` unnoticed. A second job runs `dotnet test` on `windows-latest` for every PR and push to `main`, and
  `.github/rulesets/main.json` makes it a required check. The Linux job stays as it is. *Done (#148).*

**Not in this phase:** the same as Phase 2.5's.

**Exit gate:**
- [ ] P2.5-22, P2.5-23 and P2.5-31 are done.
- [ ] The SonarCloud tasks (P2.5-32 to P2.5-38) are done, and the quality gate is green. It stays report-only
  unless a separate decision makes it blocking.
- [ ] P2.6-01 to P2.6-04 and P2.6-06 to P2.6-09 are done, and `scripts/verify-real-install.ps1` reports no FAIL on
  the owner's PC.
- [ ] Carried from Phase 2.5: Steam, GOG and EA App each have a real run in `docs/testing/phase-2.5-matrix.md`, and
  at least one beta tester from outside the project completes adopt, import, activate and rollback in the GUI
  (P2.5-08, [#70](https://github.com/arastella625/DAORework/issues/70)). The owner may carry these forward again.
- [ ] Released as a tagged version, with the audit re-run and this roadmap updated.

---

## Phase 2.8: Mods that run inside the game

**Status: released in `v0.7.0` on 2026-12-10** ([the road to 1.0](#the-road-to-10)). P2.8-01 to P2.8-03 came first, in
`v0.5.0`, so these mods were recognised and never half-installed; P2.8-04 to P2.8-09 install them. A run on Steam's
protected copy is still wanted, and isn't claimed until then. [ADR-0033](adr/0033-mods-that-run-inside-the-game.md) is
accepted. Added 2026-11-03, after comparing DAORework with the tools on Nexus.
The owner chose the same day to run it before Phase 2.7, so it comes first here; it keeps its number because Phase 2.7's
task IDs were already published. Issues are opened when the phase is scheduled.

**Goal:** a player can install a mod that puts a DLL in `bin_ship`, such as DAO Lib, with the same scan, preview, record
and undo as any other mod, and says yes to the program first. A mod that cannot be installed says so.

**Task IDs:** `P2.8-` (branch `feat/P2.8-02-game-program-mods`).

- P2.8-01 Decide it: ADR-0033 and this phase.
- P2.8-02 Never half-installed: a mod for `bin_ship`, in either of ADR-0033's two shapes, is recognised, nothing from it
  is copied into `override`, and its preview says what will happen. *Done: `ModKind.GameProgram`, and until P2.8-04
  turning one on is blocked, naming it ([screenshot](screenshots/p2.8-02/01-preview.png)).*
- P2.8-03 See what is there: `DAO_INSTALL_PROGRAM_FOUND` reports a DLL in `bin_ship` that is neither the game's nor in
  the record, or that no longer has the recorded hash. *Done (`BinShipProgramsRule`); the GOG and EA copies' own DLLs are
  still to be compared.*
- P2.8-04 Plan and apply: `PlanGameProgramMod` and `ApplyGameProgramMod` on the fix path's record, journal and backups,
  with ADR-0033's refusals. A refactor PR comes first if a shared piece is fix-only. *Done: the fix path's plan builder and its
  install-folder read became shared (`InstallPlanBuilder`, `ReadInstallState`) in a refactor first. `GameProgramLayout`
  says where each file goes, `GameProgramRules` holds §2's checks, and `ReadGameProgramFiles` checks each library copy's
  hash and header and scans the programs again. Turning on needs the player's yes (`DAO_MOD_PROGRAM_NOT_ACCEPTED`) and
  `fixes status` lists only fixes. Nothing calls the use cases yet: the window and `--allow-programs` are P2.8-05.*
- P2.8-05 Say yes to the program: the tick box in the preview, *Turn on selected* leaving these mods out, and
  `--allow-programs <modId>` on the command line. *Done: the switch opens the mod's own preview, whose *Apply* stays off
  until "I trust this mod and where I got it" is ticked ([screenshot](screenshots/p2.8-05/01-preview.png)); turning off
  needs no tick. *Turn on selected* leaves these mods out and names them. `mods activate <id> --allow-programs <id>`
  changes one by itself, and `--yes` doesn't cover it. A row shows as on while the game folder's record says so, and
  P2.8-09 says when its program files no longer match.*
- P2.8-06 What a mod needs: the catalog's `needs` list and its preview warning, with entries for DAO Lib, the controller
  mod and Luma, and a conflict entry linking DAO Lib's `dinput8.chain.dll` page. *Done for DAO Lib and the controller
  mod, read from their 0.11.0 and 2.2.1b downloads: the controller mod needs the 4 GB patch, and turning it on warns
  when it is missing, or says the patch can't go on Steam's protected copy ([screenshot](screenshots/p2.8-06/01-needs.png)).
  The two conflict, with DAO Lib's way through linked. Luma has no entry: its author hid its page on 2026-11-08 as
  unsupported, and its repository states no license (`catalog/README.md` keeps its fingerprint for when it returns).*
- P2.8-07 Fault injection: scenarios for turning a `GameProgram` on and off
  ([ADR-0014](adr/0014-fault-injection-exit-gate.md)). *Done: `mods activate --allow-programs` and `mods deactivate`
  of a made-up mod shaped like DAO Lib (two DLLs and an `.ini` into `bin_ship`, a readme left in the Library), killed
  before every write and settled with `fixes recover`, `status` and `rollback`. The gate's antivirus is a stand-in that
  answers clean, since these mods are only placed after a clean scan and Linux CI has no AMSI.*
- P2.8-08 Say so: the README, the website, the Nexus description, the plan warning, `docs/VOICE.md` and ADR-0018 stop
  promising that programs are never installed, in the same release as P2.8-05. *The app's own words, the README,
  ADR-0018, `docs/VOICE.md` (*Runs in the game*), the SDD and `HOW_IT_IS_BUILT.md` are done. The website and the Nexus
  description go live as soon as `main` changes, so they changed when 0.7.0 was published (#224), as 0.6.0's were
  (#209).*

- P2.8-09 Only the program files count (ADR-0033 §4): a mod that is on, but whose program file is gone or was changed
  outside DAORework, says so on its row and names the file; an edited `.ini` doesn't count. The switch still follows the
  record, so the mod can always be turned off, and turning it on again puts the file back. *Done: `FindProgramsNotInEffect`,
  which knows a program by how the Library classified the copy it placed, so Luma's `.addon` counts
  ([screenshot](screenshots/p2.8-09/01-not-in-effect.png), [at real scale](screenshots/p2.8-09/02-real-scale.png)).*

**Not in this phase:** mods that ship game data as well as programs; renaming a DLL; taking over a DLL placed by hand;
these mods on Linux; a replacement `daorigins.exe`, which is never in scope.

**Exit gate:**
- [x] P2.8-01 to P2.8-09 are done.
- [x] On the owner's real install, DAO Lib is turned on, loads in the game, is turned off and undone, and the folder
  ends as it started, apart from files the mod wrote itself. Luma is run the same way once its page is back and it
  states a license; its author hid it on 2026-11-08 (P2.8-06), so it doesn't hold up 0.7.0. *Passed on 2026-12-09 with
  DAO Lib 0.12.0 (#242).*
- [ ] A tester with Steam's protected executable runs ADR-0033's *Not yet seen* items, recorded in `docs/testing/`.
  Anything not run there is not claimed as supported. *Not run yet: the owner chose on 2026-12-03 to release without
  it, so 0.7.0's notes say it isn't claimed.*

---

## Phase 2.10: Makes sense

**Status: released in `v0.8.0` on 2026-12-14, with two gate items carried forward** ([the road to
1.0](#the-road-to-10)): the owner's look at every changed screen in the real window, and the hairstyle counts compared
with the character creator. Both go to 1.0's gate. Added 2026-11-15. It ran before Phase 2.9's remaining tasks and kept
its number, as Phase 2.8 did.

**Why:** on 2026-11-15 the owner said the window "isn't much for people yet", and that turning on character-creation
mods feels like nothing happens. The README's own screenshots show why: the window explains how DAORework works
(*Override mods*, *Add-ins*, *Priority 109 · loses*) more than what the player gets; Home says *Not checked yet*,
*Almost there* and *Ready* at once; most rows on Mods say *loses* with nothing to do about it; combining
`chargenmorphcfg.xml` works but only shows in the game; and the list called *Combined files* lists overlaps.

**Goal:** a player who has never modded can tell in one look whether the game is ready and what to do next, sees what
each mod gave them, with its own pictures, and finds the details only when they ask.

**The owner's choices (2026-11-15):** pictures come only from the mod's own download or from the player, so nothing is
fetched or shipped; the page is for mods the player already has, not a shop for new ones; and this release comes
before conflicts from the inside.

**Task IDs:** `P2.10-` (branch `feat/P2.10-02-one-headline`).

- P2.10-01 Decide it: this phase, the road to 1.0 changed, the roadmap page,
  [ADR-0049](adr/0049-pictures-and-words-a-mod-brings.md), [ADR-0050](adr/0050-a-calmer-window.md),
  [ADR-0051](adr/0051-the-cozy-guide.md) and their words in [VOICE.md](VOICE.md). *Done: the owner accepted the three
  ADRs on 2026-11-15.*
- P2.10-02 One headline and one next step on Home (ADR-0050 §1): one Core rule beside `NextMoves` decides both, from the
  readiness facts and the last check; the Ready card, *Almost there* and the next-step card become one card; the game is
  checked when the window opens and after each change. *Last change · Undo* stays. *Done, ahead of 0.7.0 while CI was
  down (the owner's choice, 2026-11-22): `HomeHeadlines` and `GameCheck` in Core, one card on Home with one button
  ([screenshot](screenshots/p2.10-02/01-home-one-thing-first.png), [ready](screenshots/p2.10-02/02-home-ready.png)),
  and `GameRecheck` checking on open and after each new backup, never two at once. *New downloads* and *Find the
  problem mod* still have their own cards; moving them into *Worth a look* (ADR-0050 §1) is left for P2.10-06, which
  did it.*
- P2.10-03 What you got (ADR-0050 §4): `ChargenMorphCounts` beside `ChargenMorphCombiner` counts what each mod's
  `chargenmorphcfg.xml` adds to character creation (hairstyles, faces, beards, colours, tattoos, skins), against the
  game's own copy on the player's PC where it can be read, else against what every copy shares. It shows on the row,
  in the message after turning mods on, and under *Where mods overlap*. Where nothing can be counted it says *Adds to
  character creation*, with no number. *Built while CI was down (2026-11-22), with the owner's choice to read the game's
  own copy ([ADR-0025](adr/0025-combining-chargenmorphcfg.md), amended): `ErfEntryReader` and `GameChargenMorphSource`
  find it in `packages/core/data`, `ChargenMorphTally` counts by section, `CountChargenMorphAdds` reads each copy once,
  and the row, the message and the combined file's line say it ([screenshot](screenshots/p2.10-03/01-what-you-got.png)).
  Checked on the owner's install on 2026-12-11: the game's only copy is in `packages/core/data/misc.erf`, and no patch,
  add-in or DLC archive holds another. Its sections are the ones counted; `brow_stubble_colors` and `crew_cut_colors`
  run alongside `hair_colors`, so a hair colour is counted once. Done.*
- P2.10-04 Pictures and words from the download (ADR-0049): the Library keeps a `.dazip`'s outer readme and pictures,
  shows the pictures a mod came with (never `.dds` or `.tga` textures), reads a description and author from an add-in's
  `Manifest.xml` or a readme's first paragraph, and makes small thumbnails safely. `mod.json` goes to schema 4, with a
  test that reads schema 3. Mods already in the Library are filled in from what they kept, and *Add a picture* covers
  the rest.
  *Part 1 (2026-12-03): words and pictures, schema 4 with the fill-in for mods already in the Library, and safe
  thumbnails on* About this mod *([screenshot](screenshots/p2.10-04/01-about-this-mod-pictures.png)). Part 2
  (2026-12-11):* Add a picture *and choosing the lead one, under the lead picture as the settled mock (M3) has them
  ([screenshot](screenshots/p2.10-04/02-add-a-picture.png)). Part 3 (2026-12-14): a wrapped `.dazip` download's
  readmes and pictures are kept under `download/`, scanned with the mod and never deployed, with a fault-injection case
  that kills the import at every write. Done.*
- P2.10-05 *About this mod* (ADR-0050 §3): a page for each mod with its pictures, description, author, what it adds, its
  switch, its warnings and *Open the mod's page*; kind, files, *wins/loses* and Priority go under *Details*. A mod with
  no picture shows a crest drawn in the theme's colours.
  *Built while CI was down (2026-11-23), before P2.10-04's pictures: `AboutModViewModel` and `AboutModPanel` on the
  Mods tab, reusing the row's switch, *Keep this one*, *Change options* (P2.6-85) and *Open the mod's page*; a crest
  per kind in `Shared.axaml` ([screenshot](screenshots/p2.10-05/01-about-this-mod.png)). Pictures, description and
  author join it with P2.10-04. Done.*
- P2.10-06 A calmer Mods list (ADR-0050 §2 and §5): rows show a thumbnail, the name, what the mod adds and the switch;
  kind, *wins/loses* and Priority move under *Details* on *About this mod*, and only *Could break quests* stays on it. A
  *List | Cards* switch shows the same mods as picture cards. The message after turning several mods on is one line and
  *Details*. *Combined files* becomes *Where mods overlap*, with *Could break quests* first and *Only looks* folded.
  *Part 1 (2026-12-11): the rows ([screenshot](screenshots/p2.10-06/01-calmer-rows.png),
  [what a mod adds](screenshots/p2.10-06/03-what-a-mod-adds.png)), the one-line message, and* Where mods overlap
  *([screenshot](screenshots/p2.10-06/02-where-mods-overlap.png)). Part 2: cards
  ([screenshot](screenshots/p2.10-06/04-cards.png)), remembered, with no ticking in them. Part 3:* New downloads *and*
  Find the problem mod *are steps in* Worth a look *on Home, at most three
  ([screenshot](screenshots/p2.10-06/05-worth-a-look.png)). Done.*
- P2.10-07 Release pictures: the README, website and Nexus pictures retaken, as P2.5-28 did.
  *Part 1 (2026-12-14): the README's pictures are retaken from today's window tests, with two new ones for the guide
  and* About this mod*. The website's and Nexus's are retaken too, in a pull request merged when v0.8.0 was published
  (#350), so they show what can be downloaded.*
  *Part 2 (2026-12-14): the website's and the Nexus page's pictures, the two new ones and a cover rebuilt from today's
  Home. Done.*

P2.9-03 (the cozy guide, [ADR-0051](adr/0051-the-cozy-guide.md)) shipped in this release too. P2.9-06's runs by players
from outside the project were moved to 1.0's gate on 2026-12-11.

**Not in this phase:** fetching anything from Nexus Mods or any other site (still no network access, SDD §12);
pictures in the repository or the release that come from a mod; showing mods the player doesn't have; drawing a mod's
textures or models; conflicts from the inside (0.10.0).

**Exit gate:**
- [x] P2.10-01 to P2.10-07 and P2.9-03 are done.
- [ ] Every changed screen has a headless screenshot at real scale (70 mods), and the owner has looked at each one in
  the real window. (The renders are done, with `real-scale-11` to `13` for pictures, cards and *About this mod*. The
  screens to look at are listed in [0.8.0-draft.md](release/0.8.0-draft.md).) *Partly: the owner tried a trial build
  of `main` on their own mods on 2026-12-14 and chose to release that day, before looking at every listed screen.*
- [ ] Checked read-only against scratch copies of the owner's real downloads: the pictures shown are the mods'
  previews, not their textures, and the counts for the owner's hair and face mods match what the character creator
  shows. *Pictures: passed on a scratch copy of the owner's Library once #357 left out two textures. Counts: read from
  the owner's files, but not yet compared with the character creator.*
- [x] Released as `v0.8.0`, with the roadmap page's card moved to *Out now*.

---

## Phase 2.11: The window, made

**Status: in progress, for 0.9.0** (the owner, 2026-12-09). 0.8.0 shipped on 2026-12-14.

**Why:** every piece of art exists only as exported masks, the window's frames are still a third-party pack, and the
owner wants 1.0 to feel like part of the game. The art passes ([ART-PASSES.md](../art/blender/ART-PASSES.md), Passes
29 to 36) make the window's own kit, emblems and sound studies; the mock passes
([MOCK-PASSES.md](MOCK-PASSES.md), M0 to M10) draw the whole window from them, and the owner decides each part before
anything is built.

**Task IDs:** `P2.11-`.

- P2.10-08 The art in the App *(proposed for 0.8.0 on 2026-12-02; 0.8.0 shipped without it, so it opens this phase and
  keeps its ID)*: [ADR-0052](adr/0052-our-own-art.md) is accepted. The masks from `art/blender/export/` go to
  `src/DAORework.App/Assets/Ornaments/` with a manifest, and a test holds every mask grey with alpha, with its 1x and 2x
  pair. A `TintedMask` control draws a mask with hard light over a theme token (a spike first: Avalonia has no
  hard-light blend built in). The headline marks and the crests are drawn with it. The export's bad render it waited for
  is fixed (first in [#264](https://github.com/arastella625/DAORework/pull/264); it reached `main` with
  [#367](https://github.com/arastella625/DAORework/pull/367)). *Done (2026-12-15): the spike showed Avalonia's
  own `BitmapBlendingMode.HardLight` draws it, in a headless render test, so no mask is split in two. `TintedMask`,
  the folder, its manifest (`art/blender/copy_to_app.py` copies it) and its test are in, and Home's five headline
  marks are drawn with it, all at 96: *Welcome*'s 128 waits for its full-width card (P2.11-13), and a stopped change
  keeps the signpost until Home's own task. A mod with no picture shows its kind's banner (a hammer, a key or a wheel)
  in the list, on its card and on its page, all in the heading's colour: the mock's fields divided by the mod's name
  wait for Mods' own task.*
- P2.11-01 Decide it: [ADR-0066](adr/0066-the-window-made.md), *The window, made* (from M10), is accepted
  (2026-12-09); then [ADR-0067](adr/0067-the-window-kit.md), the window kit (from Art Passes 29 to 31), and ADR-0056,
  ADR-0057, ADR-0058 and ADR-0065 accepted. *Done: the owner accepted all five on 2026-12-14, after the art stack
  reached `main` with [#367](https://github.com/arastella625/DAORework/pull/367).*
- P2.11-02 Motion (ADR-0057): a control that plays a strip and falls back to its still, the *Motion* preference, a port
  that reads Windows' animation setting, and the still while the window is in the background. *Done (2026-12-15):
  `TintedMask` plays a mark's clips where the window lets it, and Home's signpost, nail, lantern and candle arrive, the
  last two then burning. *Welcome*'s doors wait for their full-width card, the only size their clip is drawn for
  (P2.11-13); the tiles' and crests' clips wait for Mods' own task.*
- P2.11-03 The backdrop (ADR-0058): its layers drift behind the header, hold still while another loop plays, and dim
  while a status line shows an error. *Done (2026-12-15): `HeaderBackdrop` draws it behind today's header, which cuts
  the band's top until the header is 104 tall (P2.11-07).*
- P2.11-04 The kit's frames on `Card` and `NineSliceFrame`; the Kenney pack, its notice and its licence file go.
  *Done (2026-12-15): all six pieces are in. Every card and each mod's card wears gilt, a question inside a card one
  rule, every preview sheet on Mods iron; the header, the change banner and the page titles have their edges and
  divider; and *Korcari* has hairlines alone. The cards you pick a theme or a look from keep their lines until Settings' own task.*
- P2.11-05 The kit's controls, in every state. *Done (2026-12-15): buttons, switches, fields, dropdowns, check boxes,
  radio buttons, tabs, the scrollbar's thumb and the progress band, gilt on a card and iron on a sheet and the change
  banner. Each state is told apart by 30c's bar in every look with art, and *Korcari* keeps the lines it had. Sliders,
  lists and *Details* keep theirs, as ADR-0067 §6 doesn't draw them.*
- P2.11-06 The page emblems and small icons. *Done (2026-12-15): an emblem before each tab's word and beside the four
  pages' titles, and the five small icons the window shows today. *Korcari* draws them as crisp lines, written out from
  the same drawings. Search, filter, sort, undo, opens outside, folder and close come in with the pages that show them
  (P2.11-07 to P2.11-12).*
- P2.11-07 The shell, as M1 settled it: the header, the profile menu, the change banner and the footer. *Done
  (2026-12-16): the header is 104 tall with the profile and *Play* alone, *New profile…* is the menu's last entry and
  asks for a name on a sheet in the window's middle, and the change banner is under the tabs. `AskSheet` holds that
  sheet, and the pages' own move into it with their tasks. *Welcome* still says to create a profile in the header, where
  there is a button for it until there is one (P2.11-13).*
- P2.11-08 Home, as M2 settled it. *Done (2026-12-16): the last change stands beside the headline, with its mod's picture
  or crest, and its *Undo* asks right there. A change that stopped has a headline of its own, *Finish it* and *Put it
  back*, each asked first. The card says while a change is being made and once it's in, and *Play* opens its doors over
  the window. The 128 *Welcome* and the first run stay with P2.11-13. Undoing a change is asked on a sheet everywhere.*
- P2.11-09 Mods, as M3 settled it, in four parts. *The sheets are done (2026-12-16): every preview is in the window's
  middle, and a mod opens down the right with *Previous* and *Next*. So is the list: four tiles, one toolbar with *Show*
  in place of the chips, how many are ticked on the buttons that turn them on and off, and Tab through every mod. So are
  *Arrange*, *Where mods overlap* and the empty places (2026-12-17): only the mods that share files, each with its
  picture, the crossed banners and Pass 27's bookcase and keys. So are the *Add mods* sheet and the Vortex card
  (2026-12-17): every new download ticked, with what each one is, and the three steps from Vortex with one button.*
- P2.11-10 to P2.11-12 Screen by screen, as the mock settles them: Fixes and Saves; History; Settings (*Motion*).
  *Fixes' two cards are done (2026-12-18): each fix with its switch and its preview in the window's middle, the 4 GB
  patch locked on Steam's copy, and DXVK set up on one sheet. So is *When something goes wrong* (2026-12-18): *Find the
  problem mod*, started from a sheet and showing every mod it tests as its picture, and what's new since your game last
  worked, both moved from Mods. So is Saves (2026-12-18): how many saves aren't backed up, *Back up now*, and the
  backups with how many saves each holds, or the blank ledger before the first. Putting saves back is P2.11-17. So is
  Settings (2026-12-18): five parts down the side, one at a time; each look a tile by its own backdrop, a profile's own
  look chosen there, and your own look kept as it changes; *Motion* and the guide; Troubleshooting with what's wrong
  first, *Find the problem mod* pointing to Fixes, and the details to copy when asking for help. Its *Header* card
  waits for P2.11-15.*
  *History is done (2026-12-18, P2.11-11): one list for mods and fixes, newest first by day, with *Show* for one kind.
  Pointing at *Undo to here* lights the changes that go with it, the sheet names them, and their bars lift off before
  it's undone. *Undo to here* now undoes every later change of its kind (`UndoChangesTo`), not that one alone. Saves
  put back joined the list with P2.11-17 (2026-12-28).*
- P2.11-13 The first run: the Hall's lanterns and the guide, done by hand with the finished art (M8). *Done
  (2026-12-19), with [ADR-0072](adr/0072-the-first-run-made.md) accepted by the owner (2026-12-20): with no profile,
  Home is *Welcome*, the open door at 128 playing its clip, *Find your game* (which makes the first profile, named
  *Default*) and the four looks, each worn as it's pressed. Any first profile opens the Hall, whose three lanterns
  light 1.7 seconds apart as the first check finds the game, the saves and mods folders and nothing in the way (at
  once with motion off or in *Korcari*), then *Start the guide*; it's still there after a restart. With no game found
  yet it's the compass, *Choose the folder* and *Look again*, and *Play* waits. The guide is a card of its own that
  goes on by itself as each step is done: new downloads are cards to press or drag onto the bookcase, the bookcase
  fills with a book for each mod (amended 2026-12-28), *Turn them on* shows six crests and *See them all on Mods*, a crest lifts as its switch turns its mod on (or, with mods only in the
  game, *Take them over*), the doors play, and four lanterns go to their steps. *Room for backups* isn't checked yet,
  so the Hall says *Nothing in the way* until P2.9-17 checks the room on the drive. Renaming a profile is #421.*
- P2.11-14 Measured: headless screenshots at real scale (70 mods) at 100%, 150% and 200%, and the owner looks at each
  in the real window.
- P2.11-15 Your own header ([ADR-0065](adr/0065-your-own-header.md)), from an Aseprite file; before P2.11-14.
- P2.11-16 *See what it adds*, brought forward from *Try it on* (P2.12-16) by the owner, 2026-12-09: on a mod's sheet,
  every hairstyle, face and colour it adds, by name and who it's for; before P2.11-14. *Built (2026-12-18), after
  [ADR-0069](adr/0069-naming-what-a-mod-adds.md), accepted by the owner on 2026-12-19: `ChargenMorphEntries` keeps each entry's section, groups
  and `name` from the same read *What you got* counts, `ChargenMorphNames` names the entries counted, by kind, and
  `ChargenMorphFor` says who each is for from the groups above it. *About this mod* shows them under the pictures,
  one fold for each kind, and the *Turn on* preview under a mod's choices (`OptionModAdds`)
  ([screenshot](screenshots/p2.11-16/what-it-adds.png), [options](screenshots/p2.11-16/what-it-adds-options.png)).
  The owner's answers (2026-12-19): names are tidied by a fixed rule (`ChargenMorphNameTidy`), Settings can show them
  as the files write them (`namesAsWritten`; in *This window*), the list stays where it is, and
  a mod that can't be counted says why ([setting](screenshots/p2.11-16/what-it-adds-setting.png),
  [why](screenshots/p2.11-16/what-it-adds-cant-name.png)).*
- P2.11-17 Putting saves back from a backup (the owner, 2026-12-09), after its ADR
  ([ADR-0068](adr/0068-putting-saves-back.md), accepted 2026-12-19): a preview, a backup of today's saves first, and
  an entry in History; before P2.11-14. *Done (2026-12-22): *Put these saves back* on each backup asks on a sheet
  first, never while the game is open, and *Undo* in History gives exactly the saves there were. One that stops part
  way settles both ways, held by a gate that kills it before each of its writes. A bad backup is refused whole.*

**Not in this phase:** sound (its ADR comes from Art Pass 34, and the audio library is shared with P3-05, after 1.0);
the companions (Phase 2.12, after 1.0: the owner, 2026-12-09);
anything past 1.0 the mock only makes room for (M9).

**Exit gate:**
- [ ] P2.10-08 and P2.11-01 to P2.11-17 are done, and every screen matches the mock the owner settled.
- [ ] Every look, Korcari, *Motion: Off* and Windows' animations off checked on every screen.
- [ ] Released as `v0.9.0`, with the roadmap page's card moved to *Out now*.

---

## Phase 2.9: Ready for 1.0

**Status: scheduled for 0.10.0** (P2.9-01 and P2.9-02 are done with the road to 1.0), except P2.9-03, which shipped in
`v0.8.0` with Phase 2.10, and P2.9-06, whose request is out and whose runs are checked at 1.0. Added 2026-11-11; moved
from 0.9.0 on 2026-12-09; P2.9-09 to P2.9-18 added on 2026-12-19.

**Goal:** what 1.0 promises that no earlier phase covers: a guide for a first game with mods, a window usable by
keyboard and screen reader, files that every later version reads, and real players on every Windows copy.

**Task IDs:** `P2.9-` (branch `feat/P2.9-03-first-game-guide`).

- P2.9-01 Decide it: the road to 1.0, this phase, and Phase 2.7 moved after 1.0. *Done.*
- P2.9-02 The roadmap for players: `site/public/roadmap.html`, linked from the website and the Nexus description,
  in players' words ([ADR-0047](adr/0047-a-roadmap-page-for-players.md)). *Done.*
- P2.9-03 A guide for a first game with mods, the owner's *cozy guide*: a short walk through finding the game, adding
  mods, turning them on and pressing Play, that can be skipped and opened again from Settings. It builds on P2.6-36's
  first steps. An ADR comes first: what it shows, when it comes back, and its words in [VOICE.md](VOICE.md).
  *In 0.8.0 with Phase 2.10; its ADR is [ADR-0051](adr/0051-the-cozy-guide.md). Built on P2.10-02's Home while CI was down
  (2026-11-22): `CozyGuide` in Core reuses `FirstSteps`, the choice to close it is `GuideClosed` in the preferences,
  and four drawings in `Shared.axaml` take the theme's colours ([screenshot](screenshots/p2.9-03/01-turn-them-on.png)).
  Done.*
- P2.9-04 Keyboard and screen readers: every action can be reached and done by keyboard with a visible focus, and
  every control has a name a screen reader says. It starts with an audit of the window, recorded in `docs/testing/`,
  and ends with a run through Windows Narrator.
- P2.9-05 Files that last: every file DAORework keeps carries a schema version (the journal, fixes and looks already
  do), a test reads one of each as 0.3.0 onward wrote it, and an older DAORework given a newer file says so instead of
  misreading it. An ADR comes first, with what *stable* means for the command line and diagnostic codes.
- P2.9-06 Testers from outside the project, asked for from 0.7.0 on: a short test script in `docs/testing/`,
  a request on the Nexus page and the website, and GOG and EA App players first ([#5](https://github.com/arastella625/DAORework/issues/5),
  [#70](https://github.com/arastella625/DAORework/issues/70)). *The request is out: the script is
  [tester-script.md](testing/tester-script.md), asked for on the website and the Nexus page, with a section for Steam's
  protected copy that Phase 2.8's gate needs. Their runs are checked at 1.0, not before and after 0.8.0 (the owner's
  choice, 2026-12-11).*
- P2.9-07 Release 1.0.0: the version, the changelog's section, the audit re-run, this roadmap, and the roadmap page.

**Access beyond the keyboard, and comfort** (accepted by the owner, 2026-12-19; a task marked *An ADR first* still
waits on its ADR). P2.9-04 covers the keyboard and
Narrator, [ADR-0016](adr/0016-gui-themes.md) covers contrast and never colour alone, ADR-0057's *Motion* follows
Windows' animation setting, and [ADR-0066](adr/0066-the-window-made.md) §9 holds every page to 24 by 24 targets and
720 by 480. These cover the rest of what a player with low vision, slow reading or unsteady hands needs,
and the small things that keep a less technical player out of trouble. They are in the exit gate, and the road to
1.0 and the roadmap page say so (ADR-0047).

*Access:*
- P2.9-09 Bigger text: the window follows Windows' *Text size* setting (Accessibility › Text size), and *This window*
  in Settings offers a size of its own, up to 150%. An ADR first: whether the two multiply, the largest size every
  page is checked at (at least 200% in all, the size the mock and the art were checked at), the frames and emblems
  growing or holding still with the text, and whether Avalonia applies Windows' setting by itself. ADR-0066 §9's 720 by
  480 still holds at that size.
- P2.9-10 Windows' contrast themes: when a player turns one on (Aquatic, Desert, Dusk, Night sky), the window takes
  the player's own colours from Windows and drops backdrops, textures, tints and glows, as Korcari
  ([ADR-0016](adr/0016-gui-themes.md)) already does in part. An ADR first: which of the kit's parts stay, and how a
  look's own colours give way.
- P2.9-11 Messages that stay: a success message fades after 6 seconds today (`PageViewModel.SuccessFadesAfter`), too
  soon for a slow reader or a magnifier on another part of the screen (WCAG 2.2.1). *This window* offers *Messages:
  Fade / Stay*, and with *Stay* a message stays until the next action replaces it. An ADR first, amending ADR-0026's
  messages that fade and [VOICE.md](VOICE.md) rule 4.
- P2.9-12 Narrator hears what changes: in the 0.9.0 window only Home's headline, the mod list's note and Play's moment
  tell Narrator when they change. Every status line does too; a sheet takes focus when it opens, so Narrator reads its
  title; and progress (*Backing up your saves*) says when it starts and when it ends, not every step. It runs with
  P2.9-04's audit, and the audit's list in `docs/testing/` names each one.
- P2.9-13 Checks beyond the keyboard, recorded with P2.9-04's audit: it confirms ADR-0066 §7 and §9; whatever lights
  when pointed at also lights on keyboard focus (*Undo to here*); *Arrange* has a way to move a mod without dragging
  (WCAG 2.5.7), such as *Move up* and *Move down*, with no numbered positions
  ([ADR-0038](adr/0038-rows-a-sheet-and-drag.md)); the kit's states read under simulated red-green and blue-yellow
  colour blindness; and no clip flashes more than three times a second (WCAG 2.3.1).

*Comfort:*
- P2.9-14 The game is running: nothing looks for the game's process today; only a fix notices a file the game holds
  (`DAO_FIX_FILE_IN_USE`). While Dragon Age runs, the preview says *Close the game first* and turns nothing on or off,
  and *Play* doesn't start a second copy. Finding the game's process is one port in Infrastructure, with its own
  diagnostic code, which P3-05's pause while the game runs and P2.12-19 use too.
- P2.9-15 Back up saves when you press Play: a switch on Saves, kept per profile, that backs up before the game
  starts. A player who never backs up by hand still has one when a mod breaks a save. An ADR first, or a part of
  ADR-0068 once it's accepted: backups made at Play are a kind of their own with their own count, so they never push
  out one made by hand (the Saves backups keep the newest 10 of every kind today).
- P2.9-16 The window remembers itself: its size, its place and its screen, kept in the preferences. If that screen
  is gone, it opens centred on the main one. It still opens on Home (ADR-0026), where *Finish it* waits after a change
  that stopped part way.
- P2.9-17 Enough room: before a change or a backup that copies files, DAORework checks the drive has room and says so
  up front, naming the drive and how much is needed, instead of failing partway and undoing.
  When it lands, the first run's Hall changes its third lantern from *Nothing in the way* to *Room for backups*
  (ADR-0072 §2, accepted 2026-12-20; the owner chose to add this check later).

*New versions in the window* (the owner, 2026-12-19: "like most apps … see updates and even offer the update right
there within the app"). The check is P3-06, now in 1.0 ([ADR-0035](adr/0035-opt-in-update-check.md)).
- P2.9-18 Update from the window: when P3-06 finds a new version, *Update now* sits beside *Open the release*, and
  nothing is fetched until the player presses it. An ADR first, with its threat model:
  - the download only from this repository's GitHub release over `https`, and which host it may be redirected to
    (GitHub sends release files from another host);
  - what the check trusts: the build attestation's signer and this repository's release workflow, and how it is
    checked without a new package, or with one the ADR names. The release's SHA-256 only catches a broken download,
    since anyone who can change the release can change its checksum too;
  - what is sent, beyond P3-06's one request, and that it is asked each time, never automatic;
  - how the running window replaces itself (it closes, the new files take its place, and it opens again), and the way
    back, keeping the version before until the new one has started.
  Profiles, the Library and History are never touched (P2.9-05). It amends ADR-0035 §2 to §6, and the README's and
  the website's *Nothing is downloaded* change with it. `/security-review` runs on its PR.

**Not in this phase:** Linux (Phase 2.7), `nxm://` links, translations, and anything after 1.0.

**Exit gate (1.0):**
- [ ] The exit gates of Phases 2.6, 2.8 and 2.10 are met, with nothing carried forward again.
- [ ] P3-01's GFF and TLK readers, P3-08 and P3-09 are done, and P2.9-03 to P2.9-06, P2.9-09 to P2.9-18 and P3-06.
- [ ] Steam, GOG and EA App copies each have a real run recorded in `docs/testing/`, and at least two players from
  outside the project complete *Manage*, *Add mods*, *Turn on*, *Undo* and *Find the problem mod* on their own installs.
  With no help, each says whether the game is ready, and what a hair mod they turned on added (moved from 0.8.0).
- [ ] `scripts/verify-real-install.ps1` reports no FAIL on the owner's PC.
- [ ] No open issue can lose a player's mods, saves or game files.
- [ ] Released as `v1.0.0`, with the audit re-run, this roadmap and the roadmap page updated.

---

## Phase 2.7: Steam on Linux

**Status: paused until after 1.0** (decided 2026-11-11, [the road to 1.0](#the-road-to-10)), unless a Linux player
with real Steam and Proton can run P2.7-09 sooner. P2.7-01 to P2.7-06 are in `v0.5.0`, which has no Linux download yet (P2.7-08). Scheduled on
2026-11-04, after Phase 2.8. [ADR-0031](adr/0031-steam-on-linux-through-proton.md) is
accepted. Added 2026-11-04, after a trial build ran in Ubuntu under WSL.
Issues are opened when the phase is scheduled.

**Goal:** a Linux player with the Steam copy of the game, running through Proton, can find their game, manage mods,
back up saves and press Play, from a `linux-x64` download. Windows players see no change.

**Task IDs:** `P2.7-` (branch `fix/P2.7-02-known-folders`).

- P2.7-01 Decide it: ADR-0031 and this phase.
- P2.7-02 No relative paths: a known folder that does not exist yet keeps its name, and an empty one is never joined
  into a path. Today a bare home folder puts profiles and logs in the folder DAORework was started from, and `init`
  saves the relative path `BioWare/Dragon Age`. *Done: `DoNotVerify` on the three folders a home has, and the readers
  skip an empty one.*
- P2.7-03 Find Steam on Linux: `SteamLibraries` reads the native, Flatpak and Snap Steam folders and every library
  they list, wherever it is mounted, and `SteamLibraryLocator` uses it. The player can still name the folder. *Done;
  the Flatpak and Snap paths are the ones ADR-0031 takes from community reports.*
- P2.7-04 Find the documents folder in the Proton prefix: `IProtonPrefixLocator`, `DocumentsFolderSource.ProtonPrefix`
  and `DAO_PROTON_PREFIX_MISSING`. Diagnostics and `mods status` say plainly when the prefix, and the mods in it, have
  gone. *Done; `IHostPlatform`, named in P2.7-06, comes in here.*
- P2.7-05 Play on Linux: a Steam copy starts through `xdg-open`; any other copy fails with `DAO_LAUNCH_NOT_SUPPORTED`
  and points to the player's launcher. Launch messages stop saying *Windows*. *Done; the real `xdg-open` waits for
  P2.7-09.*
- P2.7-06 Advice that fits Linux: `IHostPlatform`, and DXVK is no longer suggested there. A DXVK already in the game
  folder is still recognised and can be removed. *Done: `DetectKnownItems` leaves it out of what is missing, so neither
  diagnostics nor Home suggest it.*
- P2.7-07 The window opens: `Program.Main` names the missing library in one line instead of a stack trace, and a CI
  job starts the published window under `xvfb`.
- P2.7-08 A Linux download: `DAORework-<version>-linux-x64.tar.gz` from `publish-release.ps1` and `release.yml`, with a
  checksum and a build attestation, on GitHub only.
- P2.7-09 A real run: `docs/testing/phase-2.7-matrix.md`, on a Linux machine with real Steam and Proton. It settles
  what ADR-0031 takes from community reports: the prefix's folder names and letter case, the Flatpak and Snap paths,
  and what Proton uses for Direct3D 9 in this game. *Proposed (2026-12-02): with the art and fonts checked at
  Linux's display scaling.*
- P2.7-10 Say so: the README, the website and the requirements (`libice6`, `libsm6`). The Nexus page is a separate
  decision after P2.7-09.

**Not in this phase:** GOG or EA copies under Heroic, Lutris, Bottles or Wine beyond naming the folders by hand;
Flatpak, AppImage or distribution packages; macOS; malware scanning on Linux; changing any Proton setting.

**Exit gate:**
- [ ] P2.7-01 to P2.7-10 are done.
- [ ] A Linux player with real Steam and Proton completes detect, import, activate, rollback, a save backup and Play
  in the window, recorded in `docs/testing/phase-2.7-matrix.md`. Anything not run there is not claimed as supported.
- [ ] The Windows verify script still reports no FAIL on the owner's PC.
- [ ] Released as a tagged version, with the audit re-run and this roadmap updated.

---

## Phase 3: Toolkit (file formats and GUI)

**Goal:** understand the game's data through clean-room readers and give the tooling a GUI.

**Scheduled in part (2026-11-11, [the road to 1.0](#the-road-to-10)):** P3-01's GFF and TLK readers, P3-08 and P3-09
for 0.10.0 (moved from 0.8.0 on 2026-11-15, and from 0.9.0 on 2026-12-09), and P3-06 for 0.10.0 (ADR-0035 accepted
2026-12-19). P3-02, P3-03, P3-05 and P3-12 come after 1.0. This phase's exit gate is still the real-install round trip.

- P3-01 The `DAORework.Formats` library (BCL only). Readers for ERF v2.0/v2.2, GFF v4.0 and TLK are built from public community specifications, which are cited in `docs/formats/`. DAOTools (MIT) may be ported with attribution; xoreos (GPL-3) supplies specifications and observed behavior only ([ADR-0009](adr/0009-third-party-mods-and-tools.md) tier 3). Each reader gets fuzz tests.
  *ERF done (`docs/formats/erf.md`); GFF and TLK to come. The exit gate's run over a real install is the owner's:
  `DAOREWORK_GAME_DIR` turns the test on.*
- P3-02 A data-browser CLI: list archive contents and dump GFF as JSON (for local inspection only; never redistributed).
- P3-03 Toolkit views in the GUI: archive browser and GFF viewer over the P3-01/P3-02 use cases. *(The GUI shell itself moved to P1-00; ADR-0010 decided D-4.)*
  *Proposed (2026-12-02): read-only, as* Look inside *under* About this mod › Details *and under Troubleshooting; the
  window keeps its place (MOCK-PASSES M9).*
- *P3-04 moved to Phase 2.5.*
- P3-05 A music player for the user's own files *(the owner's wish, 2026-10-29; not format work, scheduled here so it
  comes after 0.3.0)*: a folder the user chooses, played in random order, with an on/off switch and a volume, off by
  default and paused while the game runs. Turning it on the first time offers *Import music you own*: a folder
  picker, played in place and never copied, and a soundtrack Steam installed under `steamapps\music\` is offered
  when one is found (the path is checked on a real install first). DAORework ships no music: the game's soundtrack
  is never bundled (LEGAL_BOUNDARIES). Playing the music inside the game's own audio packages would need a
  clean-room reader and an ADR that settles the EULA question, and is not part of this task: that ADR is
  [ADR-0019](adr/0019-the-games-own-music.md), proposed and waiting on the owner's decision and a format check. The audio library
  needs an ADR and the ADR-0009 license check first.
  *Proposed (2026-12-02), in order: the audio library's ADR, shared with sound (Art Pass 34, ADR-0057 §8), with every
  cue also said in words or a picture (2026-12-19); shuffle,
  volume and pausing while the game runs; a Settings section and a small control in the header (ADR-0026 §2; the mock
  keeps its place, MOCK-PASSES M9); then the Steam soundtrack, once its path is checked on a real install.*

- P3-06 Knowing about new releases *(the owner's wish, 2026-10-31;
  [#19](https://github.com/arastella625/DAORework/issues/19); [ADR-0035](adr/0035-opt-in-update-check.md), accepted
  2026-12-19; in 1.0)*: an opt-in *Check for updates*, off by default and asked once, that makes one anonymous
  request to GitHub's public releases API (no account, no key, no profile or path sent), compares versions,
  and links to the GitHub release with how to check the download.
  It is DAORework's first network access, so an ADR comes first (SDD §12): what is sent, where and how often, the
  opt-in, and why GitHub rather than the Nexus API, which needs each player's own key. Installing an update itself
  (download, verify the SHA-256 and the build attestation, replace the running executables) is not part of this task:
  it is P2.9-18, with its own ADR and threat model.

- P3-07 Conflicts inside `.erf` archives, over the P3-01 reader: the resource names inside each mod's archives, in
  override and in add-ins, compared with loose override files and with each other, so a shared resource is found however
  it is packed. An add-in's own `manifest.xml` doesn't count.
  *Done: on the Combined files card ([screenshot](screenshots/p3-07/01-packed.png)). No mod is said to win: which copy
  the game uses isn't known.*
- P3-08 `.gda` tables row by row, over the P3-01 reader: when two mods ship the same table, which rows each
  changes. Combining tables whose changes do not overlap is its own ADR, with the M2DA mechanism as the first answer.
- P3-09 Talk table string ids two mods both use, over the P3-01 reader.

**New downloads** *(the owner's wish, 2026-11-03: a built-in browser so downloads are dealt with automatically;
[ADR-0034](adr/0034-picking-up-new-downloads.md), accepted, meets the wish from the player's own browser)*. Not format
work; scheduled here as P3-05 and P3-06 are. None of it goes online except what P3-12 decides.

- P3-10 Picking up new downloads: an opt-in, asked once, off by default. When the window comes back into focus,
  DAORework looks in the player's Downloads folder, wherever it is, or a folder they name. Finished archives that look
  like a Dragon Age mod are offered on a *New downloads* card, with a suggestion on Home. *Add* is the existing import,
  so nothing is added without a click, and the download itself is only ever read. `mods downloads` lists the same files.
  Needs `/security-review`: archive readers now run on files nobody chose. *Done
  ([screenshot](screenshots/p3-10/01-new-downloads.png)); run only on test folders so far.*
- P3-11 Opening a mod's page: *Open the mod's page* wherever the window names a known item's source, in the player's
  default browser, `https` links only. `ShellUriLauncher`'s error stops mentioning Steam for a web page. *Done: on the
  Library's and *Found in your game*'s rows, through `OpenModPage`; a test holds every catalog source to `https`
  ([screenshot](screenshots/p3-11/01-open-page.png)).*
- P3-12 Asking Nexus about `nxm://` links: the owner asks Nexus how a registered app should handle *Mod Manager
  Download*, for free and premium accounts. A go-ahead needs its own ADR before any code (SDD §12): the opt-in, what is
  sent, registering the app, and sharing the link type with Vortex.
  *Proposed (2026-12-02), after the go-ahead and its ADR: register the link for the user only (the registry on
  Windows, a `.desktop` file on Linux), a switch in Settings, and a download that shows with the kit's progress band
  and ends in the existing import, on the New downloads card (MOCK-PASSES M9).*

**Exit gate:** each reader round-trips every file in a real install without exceptions (verified by a local-only test that runs on the developer's machine against their own install; no game files are committed).

---

## Phase 2.12: Yours to keep (proposed)

**Status: proposed for after 1.0, for the owner (2026-12-02; the companions and *Try it on*,
2026-12-09; comfort and access, 2026-12-19).** Wishes that make a setup feel like the player's own. Each needs its ADR
before any code; the mock makes room for them (MOCK-PASSES M9).

**Task IDs:** `P2.12-`.

**Your crest** (Art Pass 28 is its parts kit; *Your crest* in ART-PASSES.md):
- P2.12-01 Its ADR: extends [ADR-0017](adr/0017-custom-looks.md)'s look per profile, ADR-0050 §3's crest and
  [ADR-0052](adr/0052-our-own-art.md) §5's headline marks.
- P2.12-02 The parts model in Core: a crest made from the profile's name the moment the profile exists.
- P2.12-03 Kept in the profile, with a schema version every later version reads (P2.9-05).
- P2.12-04 A control that draws the crest from its parts, tinted by the theme.
- P2.12-05 *Make it mine*, a sheet to change any part, and *Try another*.
- P2.12-06 The headline marks hang on the player's crest instead of the shield.

**Saved sets** (a set is which mods are on, and their order, inside one profile; a profile stays the whole
playthrough, with its folders, look and crest):
- P2.12-07 Its ADR: what a set holds, and how it differs from a profile (on 2026-11-05 the owner chose to wait, since
  profiles exist; on 2026-12-02 she chose sets inside a profile).
- P2.12-08 Switching sets is one preview, one History entry and one *Undo*.
- P2.12-09 `mods sets` on the command line.
- P2.12-10 *Share this set*: a versioned file of names, versions and hashes, never paths. Opening one lists what's
  missing with *Open the mod's page*, and downloads nothing.
- P2.12-11 *Set ▾* at the top of Mods.

**Companions** (Art Pass 33, begun with a ferret in #305; on 2026-12-09 the owner moved them here, wanting more charm
and a cuter look than there's time for before 1.0):
- P2.12-12 The art again, charm and cuteness first, shaped by the owner.
- P2.12-13 Their ADR, amending ADR-0051 §1 and §4, accepted once she's happy with them.
- P2.12-14 On the guide's card and the first run, in place of the guide's own drawings.

**Try it on** (the owner, 2026-12-09: mods like *Additional Hairs* add many choices, and people would like to see them
first; "almost like a build your own Dragon Age character with mods, to see if you like the style"):
- P2.12-15 Its ADR, after a spike: which of a mod's hair, faces, beards, tattoos and skins can be drawn from the files
  on the player's own computer. It needs readers for the game's models, textures and face shapes beyond P3-01's,
  clean-room as `LEGAL_BOUNDARIES.md` says, and a way to show a model in the window. It shares the remaster track's
  first step, a model and texture viewer. Nothing from the game or a mod is shipped or sent anywhere.
- P2.12-16 *See what it adds*, the small step first, with no models; in 1.0, as P2.11-16 (the owner,
  2026-12-09). In *About this mod*, every hairstyle, face and colour a mod adds, by name (*What you got* counts them
  already, P2.10-03), beside the download's own pictures (ADR-0049). The same list wherever a mod's options are chosen
  (#266).
- P2.12-17 *Try it on*: a character to build, race, body, hair, face, beard, skin and tattoos, from the game and every
  mod in the library, on or off. Each choice names its mod, and *Turn it on* is right there, behind its preview.

**Comfort and access, after 1.0** (accepted by the owner 2026-12-19, with Phase 2.9's P2.9-09 to P2.9-17):
- P2.12-18 *Plain letters*: a choice in *This window* that draws headings in the body's plain font instead of the
  display font's small capitals, which some players with dyslexia find hard to read.
- P2.12-19 When the game closed early, after P2.9-14: if the game ends within a minute of *Play*, Home gently offers
  *Find the problem mod* and *What changed, if your game last worked* ([ADR-0043](adr/0043-last-known-good.md)).
  Nothing is changed until the player picks it.
- P2.12-20 Your own note on a mod (*needs the Qunari fix*, *for my mage run*): kept in the Library with the mod,
  shown in *About this mod*, and never sent anywhere.
- P2.12-21 Shortcuts: Ctrl+F finds a mod, F5 presses the page's own *Look again* or *Check again*, and Ctrl+Z
  opens the preview for undoing the last change, asked first as always. Every shortcut is named in its button's
  tooltip and to Narrator.

---

## Phase 4+: The remaster track

These phases are defined once [Open Decision D-1](SDD.md#13-open-decisions) is settled.
The planning inputs will be: the Phase 3 format coverage, a survey of existing
community work, and a scoped research spike (a model/texture viewer is the usual first step).
The reference point for any engine work is xoreos ([ADR-0009](adr/0009-third-party-mods-and-tools.md)):
if that path is taken, the project contributes there rather than starting a third engine.
This phase gets its own SDD addendum before any code is written.

---

## Working rhythm

- **One task = one branch = one PR.** Keep each one small enough to review in 15 minutes.
- **Verify before the PR.** A task is shown working (CLI transcript, GUI screenshots) and checked by the owner against a real install where that matters, before its PR is opened. See CONTRIBUTING.md.
- At the end of each phase: re-run the audit, update this roadmap, and tag a release.
- If the plan is wrong, change the plan in a `docs:` PR first, then change the code.
