# ADR-0063: Knowing a mod has a newer version

- **Status:** Proposed. The first half needs no network; the second would be DAORework's first request to Nexus, so it
  waits for the owner's decision and Nexus's answer (P3-12).
- **Date:** 2026-12-08

## Context
A player finds out a mod has a newer version only by visiting its page. The owner asked (2026-12-08) whether
DAORework could tell them, and whether the roadmap has a fuller tie to Nexus. It has neither: P3-06
([ADR-0035](0035-opt-in-update-check.md)) is about DAORework's own releases, and P3-12 only asks Nexus about
*Mod Manager Download* links.

What DAORework already knows, offline:
- **A Nexus download names itself:** `Better Hair-1234-1-0-1600000000.zip` is mod 1234, version 1.0, uploaded at that
  Unix time. `ModIds.NameFromFileName` strips it for display; the library keeps the source's name.
- **Vortex's records** carry the same id and version (`VortexModNames`), and the catalog's items carry their Nexus page.
- **Two releases of a mod are two library entries** (ADR-0012's id holds the download's hash), and the copies check
  ([ADR-0039](0039-look-first-and-keep-one-copy.md)) already says *This is the same mod as …*.
- **New downloads** ([ADR-0034](0034-picking-up-new-downloads.md), P3-10) already sees a newer download land, if the
  player turned it on.

What Nexus says (read 2026-12-08):
- Its [acceptable use policy](https://help.nexusmods.com/article/114-api-acceptable-use-policy) tolerates a player's
  personal key only while an app is in testing or for personal use. A public app registers with Nexus (a test build,
  then a name, description and logo) and gets a *slug* for its single sign-on, which hands the app the player's key
  without them pasting it. Using keys "without the action being initiated by the user" is listed as unacceptable, and
  every request names the app and its version.
- The [limit][limit] is 20,000 requests a day per player, then 500 an hour.
- Not confirmed: which request is best for a mod's latest version, and whether a free account's key may make it.

## Decision

### 1. A newer download, noticed offline (P3-14)
- **The same mod:** two downloads are the same mod when their names carry the same Nexus id, or a Vortex record or the
  catalog says so. Without an id, the copies check's *looks like* stands, and nothing is called newer.
- **Newer:** the later Nexus upload time. Version text is shown but never compared: authors write versions every way.
- **What the player sees:** on the new entry, *A newer version of Better Hair*, and on New downloads the same line.
  The main button is *Use the new one*.
- **Use the new one** is one preview, one History entry and one Undo: the old one off, the new one on in its place in
  the order, and the options picked for the old one ([ADR-0053](0053-options-inside-a-mod.md)) offered again where the
  new one has the same folders. The old one stays in the Library until the player removes it (*Remove the old one*,
  ADR-0039's *Remove from Library*).
- Nothing goes online, so no opt-in is asked. Turning New downloads on is what brings a newer download in by itself.

### 2. Asking Nexus, when the player asks (P3-15)
Only after P3-12: the owner registers DAORework with Nexus and has their answer on the questions below. Until then
none of this is built.
- **Signing in:** *Sign in to Nexus* in Settings opens Nexus's sign-in page in the player's browser (Nexus's single
  sign-on, with DAORework's slug). No key is ever typed or pasted. *Sign out* forgets the key.
- **The key** stays on the player's computer, encrypted for their Windows account. It is never logged, never in a bug
  report's details, and never sent anywhere but Nexus.
- **Only when asked:** *Check for newer versions* on Mods, pressed by the player. Nothing checks on opening, on a
  timer or in the background, as the policy reads. If Nexus says a check once a day counts as asked for, that is a
  change to this ADR.
- **What is sent:** for each mod with a known Nexus id, the game (`dragonage`) and that id, with the key and the
  headers Nexus requires (`Application-Name: DAORework`, its version). No paths, no profile, no list of what is on.
- **What is done with the answer:** treated as untrusted. Only a version, an upload time and the page's link are read;
  the link must be `https` on `nexusmods.com`. Seventy mods are seventy requests at most, far under the limit; a
  `429` stops the check with *Nexus asked us to slow down. Try again later.*
- **What the player sees:** *A newer version is on Nexus* on the mod, with *Open the mod's page* (P3-11). The player
  downloads it in their browser, and §1 takes it from there.
- **Nothing is downloaded.** Downloading through the app needs *Mod Manager Download* links or Nexus's premium rules,
  which are P3-12's question and need their own ADR.

### 3. Where the code goes
- **Core:** `NexusDownloadName` (id, version text, upload time from a file name) and `NewerRelease` (is this entry
  another release of that one, and the newer), pure, with tests.
- **Application:** a `UseNewerRelease` use case over the existing preview and History, and for §2 a
  `CheckNexusForNewer` use case and an `INexusMods` port.
- **Infrastructure:** for §2, `NexusModsClient` and the sign-in, the second class allowed `HttpClient` beside
  ADR-0035's; the architecture test names both. The key's store uses Windows' data protection.
- **Words:** VOICE.md gains *A newer version of …*, *Use the new one*, *Remove the old one*, *Sign in to Nexus* and
  *Check for newer versions*. §2 also changes the README, the website and the Nexus page's "never goes online", in the
  same release, as ADR-0035 would.

## Consequences
- §1 helps every player who downloads from Nexus, with no account and no network, and builds on what P3-10 and
  ADR-0039 already do. It can land before 1.0 if the owner schedules it.
- §2 makes DAORework a registered Nexus app: the owner fills in Nexus's registration and answers to Nexus for it.
  Nexus may refuse, as its policy allows; §1 stands either way.
- A player who signs in trusts DAORework with a key that acts for their account.
  `/security-review` applies to P3-15, as it would to P3-06.
- Linux (Phase 2.7) needs its own key store before §2 runs there.

## Alternatives considered
- **A pasted personal key:** the policy tolerates it only for testing or personal use.
- **Checking on opening or daily:** what Vortex-like managers do, but the policy lists using keys without the player
  starting the action as unacceptable. Asked in P3-12 rather than assumed.
- **Comparing version text:** `1.10` against `1.9`, `v2a` against `2.0 final`; the upload time is always in order.
- **Downloading the newer version for the player:** needs *Mod Manager Download* links (P3-12) and, through the API,
  premium. Its own ADR, if ever.
- **Folding this into ADR-0035:** a different site, a different question and an account; one opt-in must not carry
  the other.
- **A project server that asks Nexus for everyone:** the policy forbids keeping players' keys on a server, and it
  would be a service to run forever.

[limit]: https://help.nexusmods.com/article/105-i-have-reached-a-daily-or-hourly-limit-api-requests-have-been-consumed-rate-limit-exceeded-what-does-this-mean
