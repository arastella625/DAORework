<!-- A draft for the owner to send by hand. One message for P3-12 (Mod Manager Download), ADR-0074 (checking a download),
     ADR-0063 (newer versions) and ADR-0073 (pictures, in its own pull request). Nothing it asks about is built. -->
**To:** support@nexusmods.com

**Subject:** Registering an app: DAORework (Dragon Age: Origins, mod 7083)

Hello,

I make DAORework, a free, noncommercial mod manager for Dragon Age: Origins. Its source is public.

- Nexus page: https://www.nexusmods.com/dragonage/mods/7083
- Source code: https://github.com/arastella625/DAORework

I already use your upload API to publish its releases. The app itself doesn't use your API today. Before I build
anything that does, I'd like to register it and check that my plans are okay with you.

**What I'd like to do, each only when the player presses a button**

1. **Check a download.** Send the file's MD5 to your v2 API (`fileHashes`), then tell the player whether it is the same
   file you host and what your virus scan found.
2. **Look for newer versions** of the mods they have. They would download them from your site, as they do now.
3. **Show a mod's main picture** beside its name, for mods they already have. DAORework would keep a small copy on that
   player's computer, credit the author and link to the mod's page. It would skip adult content. I would not host or
   share the pictures anywhere.

**My questions**

1. May a registered app use the v2 GraphQL API for these without the player signing in? If not, should I use v1 or v3
   with your single sign-on?
2. What may I tell a player about a file marked `VERIFIED`, `INTERNALLY_VERIFIED` or `MANUALLY_VERIFIED`? I plan to say
   "Nexus's virus scan found nothing", and never "safe". Is that right for all three?
3. May DAORework show mod pictures this way, and keep small copies on the player's computer? Your terms say images
   shouldn't be used separately from their accompanying text. Would the mod's name, author and a link be enough?
4. If a player turns one of these on once, may DAORework then do it for each mod they add, or check for newer versions
   once a day? Or must they press a button each time?
5. Could a registered app handle "Mod Manager Download" links for free and premium members? If so, what are the rules?
6. Your policy asks for a testing build. May I send one once I have your answers? Is there anything else you need to
   register DAORework?

If any of this isn't allowed, I'll leave it out.

Thank you,
Amber
