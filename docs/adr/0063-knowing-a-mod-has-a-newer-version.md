# ADR-0063: Knowing a mod has a newer version

- **Status:** Accepted (by the owner, 2026-12-28). The first half (§1) needs no network and is in 0.10.0. The second
  (§2) is a request to Nexus, so it waits for Nexus to register DAORework (P3-12).
- **Date:** 2026-12-08, corrected 2026-12-23 after trying Nexus's API: one page often holds several different files, and
  a mod's public details need no key. Corrected 2026-12-28 after a survey of the past year's 271 new mods: files uploaded
  since late 2018 do carry an upload time, many names hold the version, and quick requests are cut off

## Context
A player finds out a mod has a newer version only by visiting its page. The owner asked (2026-12-08) whether
DAORework could tell them, and whether the roadmap has a fuller tie to Nexus. It has neither: P3-06
([ADR-0035](0035-opt-in-update-check.md)) is about DAORework's own releases, and P3-12 only asks Nexus about
*Mod Manager Download* links.

What DAORework already knows, offline:
- **A Nexus download names its page, and sometimes its time:** `Better Hair-1234-1-0-1600000000.zip` is page 1234,
  version 1.0, uploaded at that Unix time. Older ones stop at the page (`dao_extradogslot_1_41-664.dazip`). Of the 388
  files on Dragon Age's 40 most downloaded mods, 386 names as Nexus stores them hold the page and only 15 hold a time,
  because those mods are old: in the survey, every file uploaded from 2019 until Nexus changed its names holds one.
  `ModIds.NameFromFileName` strips the numbers for display; the library keeps the source's name.
- **Except for a `.dazip` inside a zip:** the Library keeps the inner file's name (`WrappedDazipUnwrapper`), so the page
  and time on the outer zip are lost. 24 of the 242 new mods whose files could be read have a download packed so.
- **Nexus changed its file names around 2026-06-11.** A newer download is `DAOLib 0.11.0 7052 0.11.0
  2026-11-10T23-35Z h5CLGYWD.zip`: name, page, version, upload time in UTC, and Nexus's own id for that file (its API's
  `sqid`). Three real downloads were compared with the API, and the time and id matched on each. So a file uploaded since
  then says exactly what it is.
- **The version is often in the name too:** `DAOLib 0.11.0` became `DAOLib 0.12.0`. Of 185 main files in the survey with an
  older release on their page, 162 kept the same name and 23 matched only once the version was left out.
- **Some mods change fast:** 29 of the year's 271 new mods have ten or more files, counting old versions. Of the 15 with
  the most, 7 are DAO Lib plugins or mention it.
- **A page is not a mod:** 18 of those 40 pages have more than one main file, such as sizes or styles to pick between.
- **Vortex's records** carry the same id and version (`VortexModNames`), and the catalog's items carry their Nexus page.
- **Two releases of a mod are two library entries** (ADR-0012's id holds the download's hash), and the copies check
  ([ADR-0039](0039-look-first-and-keep-one-copy.md)) already says *This is the same mod as …*.
- **New downloads** ([ADR-0034](0034-picking-up-new-downloads.md), P3-10) already sees a newer download land, if the
  player turned it on.

What Nexus says (read 2026-12-08 and 2026-12-23):
- Its [acceptable use policy](https://help.nexusmods.com/article/114-api-acceptable-use-policy) tolerates a player's
  personal key only while an app is in testing or for personal use. A public app registers with Nexus (first a test build
  that works with a personal key, then a name, description and logo) and gets a *slug* for its single sign-on, which
  hands the app the player's key
  without them pasting it. Using keys "without the action being initiated by the user" is listed as unacceptable, and
  every request names the app and its version.
- The [limit][limit] is 20,000 requests a day per player, then 500 an hour.
- Its v2 API answered without an account or a key: every file on a page, with its upload date, version, and whether it is
  a main or an old one. Nexus calls v2 a work in progress. The same details need the player's key in v1, and in v3 for a file.
- Not confirmed: whether a registered app may use v2 for this without the player signing in.

## Decision

### 1. A newer download, noticed offline (P3-14)
- **The same mod:** two downloads are the same mod when they carry the same page number **and** the same name before it,
  from their file names, old style or new, a Vortex record or the catalog. A version at the end of the name is left out
  first: the one the file name gives, or one written like `v13` or `0.12.0`. A bare number (`Hair 2`) stays, since it may be
  another style. The same page with another name may be an add-on or another style, so nothing is said. Without a page
  number, the copies check's *looks like* stands.
- **The download's own name is saved at import,** as an optional field in `mod.json`, for a `.dazip` inside a zip too. A mod
  added before that has only the inner name, so nothing is said until its download is added again, which saves it.
- **Newer:** the later Nexus upload time, when both names carry one, in either style. Which version text is higher is
  never compared: authors write versions every way. The date a file was saved or added is not used: an old version can be downloaded today.
- **What the player sees:** on the new entry, *A newer version of Better Hair*, and on New downloads the same line. When
  a time is missing, *Another version of Better Hair*, with both versions as their names give them, and the player
  decides. The main button is *Use the new one*, or *Use this one* when DAORework can't say which is newer.
- **Either button** is one preview, one History entry and one Undo: the old one off, the new one on in its place in
  the order, and the options picked for the old one ([ADR-0053](0053-options-inside-a-mod.md)) offered again where the
  new one has the same folders. The old one stays in the Library until the player removes it (*Remove the old one*,
  ADR-0039's *Remove from Library*).
- Nothing goes online, so no opt-in is asked. Turning New downloads on is what brings a newer download in by itself.

### 2. Asking Nexus, when the player asks (P3-15)
Only after P3-12: Nexus has registered DAORework, from the test build in
[ADR-0074](0074-checking-a-download-with-nexus.md) §7, and answered the questions below. Until then none of this is built.
The test build doesn't have it; the email says it is planned.
- **No sign-in unless Nexus requires one.** The v2 API answered without a key. If Nexus's answer is that a registered app
  may use it so, the two points below aren't built, and the first press says what is sent, with *Check* and *Not now*.
- **Signing in, if required:** *Sign in to Nexus* in Settings opens Nexus's sign-in page in the player's browser (Nexus's single
  sign-on, with DAORework's slug). No key is ever typed or pasted. *Sign out* forgets the key.
- **The key** stays on the player's computer, encrypted for their Windows account. It is never logged, never in a bug
  report's details, and never sent anywhere but Nexus.
- **Only when asked:** *Check for newer versions* on Mods, pressed by the player. Nothing checks on opening, on a
  timer or in the background, as the policy reads. If Nexus says a check once a day counts as asked for, that is a
  change to this ADR.
- **What is sent:** for each mod with a known page number, the game (`dragonage`) and that number, with the
  headers Nexus requires (`Application-Name: DAORework`, its version), and the key only if one is required. No paths, no
  profile, no list of what is on. Nexus does see the player's internet address and which pages were asked about.
- **What is done with the answer:** treated as untrusted. Only each file's name, version, upload time and category, and the page's
  link, are read; the link must be `https` on `nexusmods.com`. A
  `429` stops the check with *Nexus asked us to slow down. Try again in 11 minutes*, using the wait Nexus gives, and
  DAORework doesn't ask again before then.
- **Many mods in one request:** v2 answers for several pages at once, so the whole Library is a few requests, one after
  another. On 2026-12-28 roughly 500 quick requests without a key were followed by an 11-minute wait. The limit
  for asking without a key isn't written down, so one request per mod isn't safe for a big Library.
- **Which file is newer:** the player's file is found among the page's files by the file id in its name, by its fingerprint
  ([ADR-0074](0074-checking-a-download-with-nexus.md)), or by its exact file name. If a main file of the same name, by §1's rule, was
  uploaded later, or Nexus lists the player's as an old version, there is a newer one. If the file can't be found, nothing
  is said to be newer.
- **What the player sees:** *A newer version is on Nexus* on the mod, with *Open the mod's page* (P3-11). The player
  downloads it in their browser, and §1 takes it from there.
- **Nothing is downloaded.** Downloading through the app needs *Mod Manager Download* links or Nexus's premium rules,
  which are P3-12's question and need their own ADR.

### 3. Where the code goes
- **Core:** `NexusFileNames` ([#431](https://github.com/arastella625/DAORework/pull/431)) grows to give the page number,
  version text and any upload time as well as the name, for both styles. `NewerRelease` says whether this entry is another
  release of that one, and the newer. Both pure, with tests.
- **Application:** a `UseNewerRelease` use case over the existing preview and History, and for §2 a
  `CheckNexusForNewer` use case and an `INexusMods` port.
- **Infrastructure:** for §2, `NexusModsClient` and the sign-in, the second class allowed `HttpClient` beside
  ADR-0035's; the architecture test names both. ADR-0074 shares the client. The key's store, if one is needed, uses
  Windows' data protection.
- **Words:** VOICE.md gains *A newer version of …*, *Another version of …*, *Use the new one*, *Use this one*, *Remove the
  old one*, *Sign in to Nexus* and
  *Check for newer versions*. §2 also changes the README, the website and the Nexus page's "never goes online", in the
  same release, as ADR-0035 would.

## Consequences
- §1 helps every player who downloads from Nexus, with no account and no network, and builds on what P3-10 and
  ADR-0039 already do. The owner put it in 0.10.0. When both
  files were uploaded since late 2018 it can say *A newer version*. For older ones, such as many of Dragon Age's most
  downloaded mods, it can often only say *Another version*, and §2 fills that in.
- §2 makes DAORework a registered Nexus app: the owner fills in Nexus's registration and answers to Nexus for it.
  Nexus may refuse, as its policy allows; §1 stands either way.
- If signing in is required, a player who signs in trusts DAORework with a key that acts for their account.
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
