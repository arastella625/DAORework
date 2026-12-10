/* What the mock remembers, and what its switches offer. */
const S = { look: "witch", state: "ready", library: "some", motion: "follow", scale: "100",
  shown: null, list: "list", filter: null, selected: new Set(), lead: {}, hall: 0, msg: "", lift: null,
  header: "look", colours: "own", own: null, ownError: "", strength: 1,
  later: "off", game: "other", system: "windows", kind: "all", part: "look", downloads: true, checking: false, checked: false,
  everywhere: "witch", worn: "witch", looks: {}, mine: null, redNote: false, find: "", show: "all", sort: "name", order: [], draft: null, arrangeAll: false,
  profiles: ["Default", "Nightmare run"], profile: "Default" };
const CHOICES = {
  look: { witch: "Witch of the Wilds", blood: "Blood and Shadow", fade: "The Fade", korcari: "Korcari", custom: "Custom" },
  state: { ready: "Ready to play", guide: "The cozy guide", hall: "The first run", nogame: "No game found yet", welcome: "Welcome",
    first: "One thing first", vortex: "Mods from Vortex", unfinished: "A change that stopped", notready: "Not ready yet", checking: "Checking your game", without: "Without your mods",
    applying: "Making your changes", applied: "Changes made", playing: "Play pressed" },
  library: { some: "A few", real: "70, as a real player's", none: "None yet" },
  motion: { follow: "Follow Windows", on: "On", off: "Off" },
  game: { other: "From GOG or a disc", steam: "From Steam" },
  system: { windows: "Windows", linux: "Linux, from Steam" },
  later: { off: "Not shown", on: "Shown" },
  scale: { 100: "100%", 150: "150%", 200: "200%" },
};
try { S.list = localStorage.getItem("mock-list") || "list"; } catch (e) { /* private browsing */ }
const app = document.getElementById("app"), view = document.getElementById("view"), sheet = document.getElementById("sheet");
function choose(key, value) { S[key] = value; document.getElementById(key).value = value; }
