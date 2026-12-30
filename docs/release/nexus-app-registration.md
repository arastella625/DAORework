# Registering DAORework with Nexus

Nexus's [API policy](https://help.nexusmods.com/article/114-api-acceptable-use-policy) has a public app register before
players use it. **Don't send the email below until step 2 is done:** it describes a build that doesn't exist yet.

## The steps, in Nexus's order

| # | Step | Who | State |
|---|---|---|---|
| 1 | Accept [ADR-0074](../adr/0074-checking-a-download-with-nexus.md) | Owner | Done, 2026-12-28 |
| 2 | Make the test build, with *Check with Nexus* and a box for a personal API key (ADR-0074 §7) | Claude | Next, once 0.9.0's window is merged |
| 3 | Try it with your own key, from your Nexus account's API page. Type it into the test build only, never into a chat, an issue or a file | Owner | |
| 4 | Send the email below with the build | Owner | |
| 5 | Make the changes Nexus asks for | Claude | |
| 6 | Send the name, short description and logo | Owner | The logo isn't made yet |
| 7 | Nexus sends a *slug*, for its single sign-on. Players then never type a key | Nexus | |

Registering isn't an endorsement by Nexus, and DAORework never says it is.

## What Nexus shows players (step 6)

- **Name:** DAORework
- **Short description:** A free mod manager for Dragon Age: Origins. It asks Nexus whether a download is the same file
  Nexus hosts, only when you press the button.
- **Logo:** fairly high resolution, and easy to see on a dark background.

## The email (step 4)

**To:** support@nexusmods.com

**Subject:** Registering an app: DAORework (Dragon Age: Origins, mod 7083)

**Attach or link:** the test build. *[link goes here]*

Hello,

I make DAORework, a free, noncommercial mod manager for Dragon Age: Origins. I'd like to register it to use your API, and
here is a testing build that works with a personal API key: *[link goes here]*

- Nexus page: https://www.nexusmods.com/dragonage/mods/7083
- Source code: https://github.com/arastella625/DAORework

**To try it**

1. Open the test build and paste a personal API key into the box marked *Test build for Nexus*. It is forgotten when the
   window closes.
2. Add any Dragon Age: Origins mod downloaded from your site.
3. Open *About this mod* and press *Check with Nexus*. The first time, it says what is sent; press *Check*.

**What it does:** it sends the file's MD5 to your v2 API (`fileHashes`), then says whether it is the same file you host
and what your virus scan found. One press is one request. Nothing is sent on opening, on a timer or in the background.
The released app doesn't have this, and won't until you have registered it.

**What I'd like to add later, if you agree**

- **Look for newer versions** of the mods a player has, when they press a button. One request would ask about many mods
  at once, and the app would wait as long as you say after a 429. They would still download from your site.
- **Show a mod's main picture** beside its name, for mods they already have. DAORework would keep a small copy on that
  player's computer, credit the author, link to the mod's page and skip adult content.
- **Handle "Mod Manager Download" links.**

**My questions**

1. May a registered app use the v2 GraphQL API for this without the player signing in? If not, should I use v1 or v3 with
   your single sign-on?
2. What may I tell a player about a file marked `VERIFIED`, `INTERNALLY_VERIFIED` or `MANUALLY_VERIFIED`? The build says
   "Nexus's virus scan found nothing", and never "safe". Is that right for all three?
   And what does `QUARANTINED` promise? Some of my own older, archived uploads have it, so I plan to say it can be a false
   alarm and link to the mod's page.
3. May DAORework show mod pictures as described? Your terms say images shouldn't be used separately from their
   accompanying text. Would the mod's name, author and a link be enough?
4. If a player turns one of these on once, may DAORework then check each mod they add, or look for newer versions once a
   day? Or must they press a button each time?
5. What are the rules for "Mod Manager Download" links, for free and premium members?

If any of this isn't allowed, I'll leave it out. When you're happy with the build, I'll send the name, description and logo.

Thank you,
Amber
