# ADR-0061: The window's thread only shows things

- **Status:** Accepted (by the owner, 2026-12-08, merging #294; confirmed 2026-12-19)
- **Date:** 2026-12-08

## Context
Avalonia draws the window, runs highlights and takes clicks on one thread. Nearly all of DAORework's work ran there
too: a view model awaited a use case, and the use case read, parsed, hashed and compared on the same thread until its
first truly asynchronous wait, and on a made-up disk until the end. Only three things ran off it (looking for new
downloads, *Look before adding* and removing copies). P2.6-44 measured the cost on `RealScaleLibrary`: the window was
held for well over a second after every change, so a button didn't highlight and a press seemed to do nothing.

A made-up disk that notes the code reaching a file on the window's thread (P2.6-48) found about 60 places in 35 view
models, led by *Arrange*'s plan, *Taking over from Vortex*, *Found in your game*, the Library, planning a mod and
applying a change. Nothing in the SDD says which thread a use case runs on, so this needs a rule.

## Decision
1. **A view model runs each use case with `Task.Run`, and works with what it returns after the await.** Avalonia's
   synchronization context brings the await back to the window's thread, so rows, lists and messages are only changed
   there. This covers reading, comparing and planning, and the changes themselves: `ChangeInProgress` runs a change's
   work with `Task.Run`, and makes its `Progress<T>` on the window's thread first, so the reports come back there.
2. **What a use case needs from the window is read before it starts.** The lambda captures only locals, parameters and
   the use case. A request built from a property, such as `ProfileName`, is built on the line before, on the window's
   thread, so nothing the player can change is read from another thread.
3. **What makes or shows something on screen stays on the window's thread.** The file picker, a look's brushes and
   pictures, and the theme are not moved; only the use cases they call are.
4. **The Mods tab's refreshes run one at a time.** With the window free, a profile picked or a change made during a
   refresh would start another refresh beside it, and the older one could show last. `PanelRefreshes` makes each wait for
   the one asked for before it, in order, and opens the Library reading of [ADR-0059](0059-one-reading-of-the-library.md)
   for it. A refresh asked for inside another runs at once as part of it, so it can't wait for itself.
5. **Checked by a made-up disk.** `WatchedFileSystem` in the window's tests notes any file reached on the window's
   thread while watched. Picking a profile, and planning, applying and refreshing after turning a mod on, at real scale,
   reach none.

## Consequences
- The window stays free while work runs: a press highlights and the footer says what is happening (P2.6-45).
- Work that used to take turns on one thread can now run at the same moment. The Application and Infrastructure
  services are stateless or made for one job (`LibraryCopies`, `InstallPlanBuilder`), and the Library reading follows
  its flow into `Task.Run`, since an `AsyncLocal` travels with it. Changes still run one at a time (`ChangeInProgress`).
- A preview can read while a change is writing, as it already could between a change's awaits. DAORework's records are
  replaced whole (`AtomicWrite`, `AtomicJsonFile`), so a reader sees one before or after, and the change's own refresh
  follows and shows where it ended.
- A profile picked while a refresh runs reaches the Mods tab when that refresh ends, under a second at real scale. Until
  then the tab shows, and acts on, the profile it shows: its panels point at a profile as they read it, so pointing some
  of them at once would leave the tab split between two.
- The command line has no window and is unchanged.
- Every new call from a view model to a use case follows rule 1. A new flow that the tests don't watch could still
  reach a file on the window's thread; a test that watches it is how to be sure.

## Alternatives considered
- **`ConfigureAwait(false)` in the use cases.** Only what follows a use case's first truly asynchronous wait would leave
  the window's thread. Listing folders, checking files and parsing come before it, and the Application layer would have
  to know a window exists.
- **`Task.Run` inside Infrastructure's adapters.** Reading would leave the thread, but planning and comparing in Core and
  Application would not, and each adapter would need it.
- **One helper that takes the use case and its request.** It would make rule 2 hold by construction, but it is a second
  way to say `Task.Run`, and three places already use `Task.Run` directly.
