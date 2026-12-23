# ADR-0074: Checking a download with Nexus

- **Status:** Proposed. It would send a request to Nexus, so it waits for the owner's decision and for Nexus's answer
  ([the email](../release/nexus-app-registration.md), P3-12). If accepted, it amends
  [ADR-0018](0018-mod-safety.md) §3. Nothing is built before both.
- **Date:** 2026-12-23

## Context
The owner asked (2026-12-23) whether DAORework is missing something in Nexus's API, such as verified downloads.

ADR-0018 §3 recognizes a download by its SHA-256, but only for the few mods in our catalog. For any other mod, DAORework
can't say whether a file is the one its author uploaded. Nexus can: it keeps a fingerprint and a virus scan result for
the files it hosts.

What Nexus's API does (tried 2026-12-23, without an account or a key):
- **Its v2 API finds a file by its MD5** (`fileHashes`) and answers with the mod, the file, its version, its size and its
  scan status. ADR-0035 and ADR-0049 say Nexus's API needs each player's key; for this question it answered without one.
- **The scan status is a list:** `VERIFIED`, `INTERNALLY_VERIFIED`, `MANUALLY_VERIFIED`, `QUARANTINED`, `TOO_LARGE`,
  `NOT_SCANNED` and others. Its newer v3 API sorts files into *cleared*, *pending*, *quarantined* and *unverified*.
- **Dragon Age is covered:** of the 388 files on its 40 most downloaded mods, 385 are verified and 3 were too large.
- **One MD5 can match many files.** The MD5 of an empty file matches 497, across several games.
- Nexus calls v2 a work in progress that may change. Its
  [policy](https://help.nexusmods.com/article/114-api-acceptable-use-policy) has a public app register.

Not confirmed: whether a registered app may use v2 this way, what each scan status promises, and a real Dragon Age
download checked from start to finish.

## Decision

### 1. Only with Nexus's yes, and only when the player asks
- The owner registers the app and has Nexus's yes to this use first. If Nexus says no, this ADR is rejected and
  ADR-0018 stands as it is.
- *Check with Nexus* is on *About this mod*. **The first time,** it says what is sent and where, with *Check* and *Not
  now*. *Not now* sends nothing. Settings turns it off again.
- Nothing is checked on opening, on a timer, or by itself when a mod is added.
- There is no sign-in unless Nexus requires one. Then it is [ADR-0063](0063-knowing-a-mod-has-a-newer-version.md) §2's.

### 2. What is sent
The file's MD5, with the app's name and version. Never a file name, a path, a profile, or which mods are on. Nexus does
see the player's internet address and which file was asked about, and §1's first question says so.

### 3. What counts as a match
- The MD5 **and** the size in bytes are the same, and the file belongs to Dragon Age: Origins.
- MD5 can be forged on purpose, so a match is never called proof. The antivirus scan at import and the rules for programs
  (ADR-0018, ADR-0033) stay exactly as they are, whatever Nexus says.
- When several files match, the one on the mod's own page is shown, if its page number is known; otherwise the newest.

### 4. What the player sees

| Nexus's answer | What it says |
|---|---|
| A match, scan passed | *This is the same file as Extra Dog Slot 1.41 on Nexus. Nexus's virus scan found nothing.* |
| A match, not scanned, too large or still waiting | *This is the same file as … on Nexus. Nexus hasn't finished a virus scan of it.* |
| A match, quarantined | ⚠ *Nexus has blocked this file as possibly harmful.* With *Turn off* if it is on, and *Remove from Library* |
| No match | *Nexus doesn't have this exact file. It may come from another site, or have been changed.* |
| No answer | *Couldn't reach Nexus. Try again later.* |

- Never *safe*, and never *verified* on its own: a player would read it as a promise (ADR-0018 §2).
- No match is not a warning. Mods from other sites are ordinary.
- A status DAORework doesn't know counts as not scanned.
- The answer is kept with its date (*Checked with Nexus today*), because Nexus can quarantine a file later.

### 5. Which mods can be checked
- The MD5 and size are taken **at import**, from the file the player added, before anything is unpacked. For a `.dazip`
  inside a zip that is the outer zip, since that is what Nexus holds. Both are saved in `mod.json` as optional fields, in
  that file's next schema.
- DAORework keeps a mod's files, not its download. A mod added earlier, from a folder, or taken over from the game has
  nothing to compare, and says *Add its download again to check it with Nexus*.
- Saving the MD5 and size is offline and can land first, so more mods are ready when the check arrives.

### 6. Where the code goes
- **Core:** what counts as a match and which sentence follows, pure, with tests.
- **Application:** a `CheckDownloadWithNexus` use case and an `INexusFileLookup` port.
- **Infrastructure:** the one Nexus client ADR-0063 names. The answer is untrusted: known fields only, a size limit, a time
  limit, no redirects, and any link must be `https` on `nexusmods.com`.
- **Words:** VOICE.md gains *Check with Nexus* and §4's lines. The README, the website and the Nexus page stop saying
  DAORework never goes online, in the same release, and say what this sends.

## Consequences
- A player can tell a real download from a changed copy for mods hosted on Nexus, not only those in our catalog.
- **It starts small.** Most of a Library taken over from the game folder can't be checked until its downloads are added again.
- *Never goes online* becomes *never goes online unless you turn it on*. Each feature keeps its own yes.
- v2 may change without warning. When it does, the check says it couldn't reach Nexus, and nothing else is affected.
- MD5 is used here only to ask Nexus's question. The Library, plans and catalog stay on SHA-256.
- `/security-review` applies. It is a new task, P3-17, after P3-12.

## Alternatives considered
- **Growing the catalog's SHA-256 list by hand:** offline, but Dragon Age has over 4,000 mods on Nexus.
- **Checking every mod by itself when it is added:** more helpful, but the player hasn't asked each time. The email asks
  Nexus; a yes would be a change to this ADR.
- **Refusing a file Nexus doesn't know:** it would block every mod from another site.
- **VirusTotal:** ADR-0018 rejected it, and Nexus already scans its own files.
- **Nexus's v1 or v3 API:** v1 can look up an MD5 but needs the player's key. v3 needs one for file details, has no MD5
  lookup, and marks most of itself experimental.
