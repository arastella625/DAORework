/* Room for what comes after 1.0 (M9), shown when the After 1.0 switch says so: each has a place in the six tabs. */
const later = () => S.later === "on", linux = () => S.system === "linux";
const after = (html) => later() ? `<div data-after>${html}</div>` : "";
function panel(title, body) { // a sheet to look at, with nothing to apply
  openSheet(`<div class="sheet-back"><div class="card sheet wide" role="dialog" aria-modal="true" aria-labelledby="sh">${frame("sheet")}<h3 id="sh">${title}</h3>${body}
    <div class="acts"><button class="btn" type="button" data-act="cancel">Close</button></div></div></div>`);
  sheet.querySelector("[data-act=cancel]").focus();
}

const rows = (html) => html && `<div class="wal">${html}</div>`; // lines on a sheet, as a card has them

/* Saved sets (P2.12-07 to -11): which mods are on, inside one profile. */
const SETS = {}; // by library
const idsOf = (mods) => mods.map((m) => m.id);
const inSet = (mods, looks = order()) => idsOf([...looks, ...mods.filter((m) => m.kind !== "override")]); // in order, so the last wins
const setNow = () => inSet(MODS.filter((m) => m.on));
function sets() {
  const calm = MODS.filter((m) => !m.warn), looks = calm.filter((m) => m.kind === "override");
  return SETS[S.library] ||= { "Everything": inSet(calm, looks), "Just the looks": idsOf(looks) };
}
function setMenu() {
  const on = setNow().join(), now = Object.keys(sets()).find((name) => sets()[name].join() === on);
  const option = (v, words = v) => `<option value="${v}" ${v === now ? "selected" : ""}>${words}</option>`;
  return `<label class="dim" data-after>Set ${box(`<select class="field" data-sets aria-label="Set">${now ? "" : '<option value="">Your own mix</option>'}${Object.keys(sets()).map((name) => option(name)).join("")}
    ${option("+save", "Save these as a set…")}${option("+share", "Share this set…")}${option("+open", "Open a set someone sent…")}</select>`, true)}</label>`;
}
const named = (mods) => mods.length > 3 ? `${mods.length} mods` : inWords(mods.map((m) => m.name));
function wearSet(name) { // one preview, one entry in History, one Undo
  const ids = sets()[name], keeps = (m) => ids.includes(m.id) && (m.on || !inGame(m) || !linux()); // no program goes on in Linux
  const on = MODS.filter((m) => !m.on && keeps(m)), off = MODS.filter((m) => m.on && !keeps(m));
  change(`Switch to ${name}`, [...(on.length ? [`Turns on ${named(on)}.`] : []), ...(off.length ? [`Turns off ${named(off)}.`] : []), ...warnings(on), "Puts them in the order the set keeps.", "Your saves and settings stay as they are.", "You can undo it in History."],
    { mods: [...on, ...off], body: trust(on), picks: on.flatMap((m) => picksFor(m)), then: () => {
      const was = MODS.map((m) => [m, m.on]);
      for (const m of MODS) m.on = keeps(m);
      record(`Switched to ${name}`, { was, order: S.order });
      S.order = ids; S.selected.clear(); route(); say(`Switched to ${name}.${gained(on)}`);
    } });
}
const SET_ASKS = {
  "+save": () => ask("Save these as a set", ["Keeps which mods are on, and their order."], { go: "Save",
    body: `<label class="ask">Name ${box('<input class="field" id="set-name" maxlength="30" autocomplete="off" placeholder="Such as: second playthrough">')}</label>`,
    then: (form) => { const name = clean(form.querySelector("#set-name").value).trim() || "My set"; sets()[name] = setNow(); route(); say(`Saved ${name}.`); } }),
  "+share": () => ask("Share this set", ["Saves one small file: your mods' names, versions and order.", "Your mods and folders stay on this computer.", "Whoever opens it sees which mods they have, and where to get the rest."],
    { go: "Save the file", then: () => say("Saved to your desktop.") }),
  "+open": () => ask("Cozy Ferelden", [`You have ${modCount(onCount())} of ${onCount() + 2}.`, "DAORework downloads nothing: you get each mod from its own page."], { go: "Save as a set",
    body: rows(["Candlelit Camp", "Softer Rain"].map((name) => line("", name, "You don't have this one.", `<button class="btn" type="button" data-act="nolink">Open its page ${icon("opens-outside")}</button>`)).join("")),
    then: () => { sets()["Cozy Ferelden"] = setNow(); route(); say("Saved Cozy Ferelden."); } }),
};
document.addEventListener("change", (e) => {
  if (!e.target.matches("[data-sets]")) return;
  const to = e.target.value;
  route(); // until it's applied, the menu says what's on now
  (SET_ASKS[to] || (() => wearSet(to)))();
});

/* Your own music (P3-05): a button in the header, the rest in Settings. */
const music = { found: false, playing: false };
function musicButton() {
  const words = music.playing ? "Stop the music" : "Play your music";
  return `<button class="btn" type="button" data-after data-act="music" aria-label="${words}" title="${words}">${music.playing ? "❚❚" : "♪"}</button>`;
}
function playMusic(on) { music.playing = on; drawShell(); route(); document.querySelector("#bar [data-act=music]")?.focus(); } // the header's row is drawn again
function findMusic() {
  ask("Play your own music", ["Plays your files where they are, in random order.", "Stops while the game runs."], { go: "Choose a folder",
    body: rows(S.game === "steam" ? line(icon("folder", "var(--text2)", 20), "Music Steam installed", "Found beside your game.", button("Use it", 'data-act="apply"')) : ""),
    then: () => { music.found = true; playMusic(true); } });
}
const soundLines = () => after(line("", "Sound", "A small sound when a mod goes on or a change is undone.", sw({ id: "sound", name: "sound", on: !!S.sound }, "sound"))
  + line("", "Music", music.found ? "Your own music, in random order. It stops while the game runs." : "Your own music, played from the header.",
    music.found ? `<span class="switched"><input type="range" min="0" max="100" value="60" aria-label="How loud">${button("Change folder")}</span>` : button("Choose a folder", 'data-act="music"')));

/* Nexus's Mod Manager Download (P3-12): it arrives on Home, and waits for you like any other download. */
const nexusRow = () => S.nexus === false ? "" : after(line(icon("folder", "var(--text2)", 20), "Better Skies is on its way", `From Nexus: 18 of 42 MB<span class="band part-way"><span></span></span>`, button("Cancel", 'data-act="nexus"')));
const nexusLine = () => after(line("", "Nexus's Mod Manager Download", "That button opens DAORework, and the mod waits here until you add it. Vortex uses the same button, so only one of them can have it.", sw({ id: "nexus-links", name: "Nexus's button", on: !!S.nexusLinks }, "nexus-links")));

/* Try it on (P2.12-17): a character, from the game's choices and every mod's, on or off. */
const tried = { who: "Human women", hair: "game|0", face: "game|0" };
function choicesOf(what, chosen) {
  const group = (label, id, n) => `<optgroup label="${label}">${Array.from({ length: Math.min(n, 8) }, (_, i) => `<option value="${id}|${i}" ${chosen === `${id}|${i}` ? "selected" : ""}>${label}, ${i + 1}</option>`).join("")}</optgroup>`;
  return group("From the game", "game", 6) + MODS.filter((m) => m.adds?.[what]).map((m) => group(m.name, m.id, m.adds[what])).join("");
}
function tryOn(id) {
  const m = MODS.find((x) => x.id === id);
  if (m?.adds?.hairstyles) tried.hair = `${id}|0`; else if (m?.adds?.faces) tried.face = `${id}|0`;
  panel("Try it on", `<div class="try"></div>`); showTried();
}
function showTried() {
  for (const of of ["hair", "face"]) if (!tried[of].startsWith("game|") && !MODS.some((m) => m.id === tried[of].split("|")[0])) tried[of] = "game|0";
  const pick = (of, words, options) => `<label class="ask">${words} ${box(`<select class="field" data-try="${of}">${options}</select>`, true)}</label>`;
  const from = ["hair", "face"].map((of) => MODS.find((m) => m.id === tried[of].split("|")[0])).filter((m, i, all) => m && all.indexOf(m) === i);
  sheet.querySelector(".try").innerHTML = `<img src="${picture(hash(tried.who + tried.hair + tried.face) % 60, "hair", 300, 340)}" alt="A made-up portrait">
    <div>${pick("who", "Who", WHO.map(([who]) => `<option ${who === tried.who ? "selected" : ""}>${who}</option>`).join(""))}${pick("hair", "Hair", choicesOf("hairstyles", tried.hair))}${pick("face", "Face", choicesOf("faces", tried.face))}
      ${rows(from.map((m) => line(thumb(m), m.name, m.on ? "On" : "Off, so not in your game yet", m.on ? "" : button("Turn it on", `data-act="try-turn" data-id="${m.id}"`))).join(""))}</div>`;
}
document.addEventListener("change", (e) => {
  if (!e.target.dataset.try) return;
  tried[e.target.dataset.try] = e.target.value; showTried();
  sheet.querySelector(`[data-try="${e.target.dataset.try}"]`).focus();
});

/* Look inside (P3-03): what a mod's files say, to read and no more. */
function lookInside(m) {
  const name = m.name.toLowerCase().replace(/[^a-z0-9]+/g, " ").trim().replaceAll(" ", "_");
  const files = [...(m.adds ? [] : [[`${name}.uti`, "An item", { Name: m.name, Kind: "Robe", Value: "20 silver" }]]), [`${name}.mmh`, "A model", { Points: "2,140", "Painted with": `${name}_d.dds` }], [`${name}_d.dds`, "A picture on a model", { Size: "1024 × 1024" }]];
  panel(`Inside ${m.name}`, `<p class="dim">To read only: nothing here can be changed.</p>${files.map(([file, what, says]) => `<details class="inside"><summary><span class="path">${file}</span><span class="dim">${what}</span></summary><dl class="kv">${Object.entries(says).map(([k, v]) => `<dt>${k}</dt><dd>${v}</dd>`).join("")}</dl></details>`).join("")}`);
}
const LATER_ACTS = {
  ...CREST_ACTS,
  music: () => music.found ? playMusic(!music.playing) : findMusic(),
  sound: () => { S.sound = !S.sound; route(); },
  nexus: () => { S.nexus = false; route(); view.querySelector(".wal .btn")?.focus(); }, "nexus-links": () => { S.nexusLinks = !S.nexusLinks; route(); },
  "try-on": (t) => tryOn(t.dataset.id), "try-turn": (t) => preview([MODS.find((m) => m.id === t.dataset.id)], true),
  inside: (t) => lookInside(MODS.find((m) => m.id === t.dataset.id)),
};
