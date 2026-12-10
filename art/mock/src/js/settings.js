/* Settings (M7): its parts listed down the side, one shown at a time. looks.js has the first. */
const PARTS = { look: "Look", window: "This window", downloads: "New downloads", folders: "Game folders", help: "Troubleshooting" };
const PART = { look: lookPart, window: windowPart, downloads: downloadsPart, folders: foldersPart, help: helpPart };
function settingsView() {
  return `<div class="settings"><nav class="rail" aria-label="Settings">${Object.entries(PARTS).map(([key, words]) =>
    `<button type="button" data-act="part" data-part="${key}" ${key === S.part ? 'aria-current="true"' : ""}>${words}</button>`).join("")}</nav>
    <div class="shown"><div class="status" role="status" data-msg>${S.msg}</div>${PART[S.part]()}</div></div>`;
}

function windowPart() {
  const later = '<span class="locked">After 1.0</span>';
  return card("This window", line("", "Motion", "Whether the pictures move. Windows' own setting decides, unless you pick.", box(`<select class="field" data-choice="motion" aria-label="Motion">${choices(Object.keys(CHOICES.motion), S.motion, (k) => CHOICES.motion[k])}</select>`, true))
    + (S.later === "on" ? line("", "Sound", "A small sound when a mod goes on or a change is undone.", later) + line("", "Music", "Your own music, in the header.", later) : "")
    + line("", "The guide", "See the four steps to a first game again.", button("Show it again", 'data-act="guide"')));
}
function downloadsPart() {
  return card("New downloads", line("", "Notice mods I download", "DAORework looks in this folder and offers to add what it finds. It only reads the folder, and adds nothing until you say so.",
    sw({ id: "downloads", name: "noticing new downloads", on: S.downloads }, "downloads"))
    + (S.downloads ? line(icon("folder", "var(--text2)", 20), "Your Downloads folder", "2 new downloads are waiting there.", button("Change folder", 'data-act="nothing"')) : ""));
}

/* Where the game is, for this profile */
const GAME_AT = { other: "E:\\Games\\Dragon Age Origins", steam: "E:\\SteamLibrary\\steamapps\\common\\Dragon Age Ultimate Edition" };
function foldersPart() {
  const lost = S.state === "nogame", change = button("Change", 'data-act="nothing"'), ok = icon("ok", "var(--success)", 20);
  const path = (words) => `<span class="path">${words}</span>`;
  return card(`Game folders for ${clean(S.profile)}`,
    line(lost ? icon("warning", "var(--warning)", 20) : ok, "Your game", lost ? "Not found yet." : path(GAME_AT[S.game]), lost ? button("Choose the folder", 'data-act="nothing"') : change)
    + line(ok, "Your saves and mods", path("D:\\Documents\\BioWare\\Dragon Age"), change)
    + line("", "Play starts", "The launcher has the game's own settings, such as screen size.", box('<select class="field" aria-label="Play starts"><option>The game</option><option>Its launcher</option></select>', true))
    + line("", "Moved something?", "DAORework looks on every drive, and in Steam's and GOG's own lists.", button("Find them again", 'data-act="find-folders"')));
}

/* What's wrong, if anything, and what to send when asking for help */
function checks() {
  if (S.state === "nogame") return [["warning", "Your game wasn't found", "DAORework can't check anything else until it is.", button("Game folders", 'data-act="part" data-part="folders"')]];
  const look = MODS.filter((m) => m.on && m.warn), on = onCount();
  return [...look.map((m) => ["warning", m.name, m.warn, `<a class="btn" href="#mod-${m.id}">See it</a>`]),
    ...(F.laa || S.game === "steam" ? [] : [["info", "The 4 GB patch is off", "The game can use only 2 GB of memory, which large mods run out of.", '<a class="btn" href="#fixes">See Fixes</a>']]),
    ["ok", "Your game was found", S.game === "steam" ? "From Steam." : "From GOG or a disc."],
    ["ok", "Your mods folder can be changed", "Nothing is locking it."],
    ["ok", on ? `${modCount(on)} in place` : "No mods are on", on ? "Every file is where it should be." : "So there's nothing to check there."]];
}
function helpPart() {
  const all = checks(), wrong = all.filter(([is]) => is === "warning").length;
  const tint = { warning: "var(--warning)", info: "var(--accent-text)", ok: "var(--success)" };
  const rows = S.checking ? '<div class="band quick" role="progressbar" aria-label="Checking"><span></span></div>'
    : `<div class="health" ${S.checked ? 'data-fresh=""' : ""}>${all.map(([is, title, words, end]) => line(icon(is, tint[is], 20), title, words, end)).join("")}</div>`;
  const title = S.checking ? "Checking your game" : wrong ? `${wrong} thing${wrong === 1 ? " needs" : "s need"} a look` : "Nothing looks wrong";
  return `<section class="card wal">${frame("card")}<div class="mods-head"><h3>${title}</h3>${button("Check again", `data-act="check" ${S.checking ? "disabled" : ""}`)}</div>${rows}</section>`
    + card("Still something wrong?", line("", "Find the problem mod", "If the game crashes or looks wrong, this finds the mod behind it in a few tries.", '<a class="btn" href="#fixes">Go to Fixes</a>')
      + line("", "Ask for help", "Copies your mods and the last check, as text to paste.", button("Copy details", 'data-act="copied"'))
      + line("", "Report a bug", "Saves one file with the details and DAORework's logs. Nothing is sent: you choose who gets it.", button("Save the file", 'data-act="bundled"')));
}
let checking;
const SETTINGS_ACTS = {
  part: (t) => { S.part = t.dataset.part; route(); },
  downloads: () => { S.downloads = !S.downloads; route(); },
  "find-folders": () => { if (S.state === "nogame") choose("state", "ready"); route(); say("Found your game, and your saves and mods."); },
  check: () => {
    S.checking = true; route(); clearTimeout(checking);
    checking = setTimeout(() => { S.checking = false; S.checked = true; route(); S.checked = false; }, 1800);
  },
  copied: () => say("Copied."), bundled: () => say("Saved to your desktop."),
};
