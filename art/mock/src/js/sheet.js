/* The preview sheet, and the words after a change. */
let fadeTimer;
function say(text) {
  S.msg = text;
  for (const el of document.querySelectorAll("[data-msg]")) { el.dataset.fading = "false"; el.innerHTML = text; }
  clearTimeout(fadeTimer);
  fadeTimer = setTimeout(() => { S.msg = ""; for (const el of document.querySelectorAll("[data-msg]")) el.dataset.fading = "true"; }, 7000);
}
const inWords = (parts) => [parts.slice(0, -1).join(", "), parts.at(-1)].filter(Boolean).join(" and ");
function gained(mods) {
  const total = {}; let uncounted = false;
  for (const m of mods) {
    if (!m.adds) continue;
    if (m.adds.uncounted) uncounted = true;
    else for (const [k, n] of Object.entries(m.adds)) total[k] = (total[k] || 0) + n;
  }
  const parts = Object.entries(total).map(([k, n]) => `${n} more ${k}`);
  return parts.length ? ` Character creation has ${inWords(parts)}.` : uncounted ? " Adds to character creation." : "";
}
/* What a change will do, and Apply. opts.mods shows whose change it is; opts.picks has each choice a mod's options
   leave (ADR-0053 section 5), and Apply waits for them all; opts.body is what else it asks; opts.then makes the change. */
function ask(title, points, { mods = [], picks = [], body = "", go = "Apply", then }) {
  openSheet(`<div class="sheet-back"><div class="card sheet" role="dialog" aria-modal="true" aria-labelledby="sh">${frame("sheet")}
    <div class="ask-head">${mods.slice(0, 5).map(thumb).join("")}<h3 id="sh">${title}</h3></div>
    ${body}${picks.map(pickFrom).join("")}<ul>${points.map((p) => `<li>${p}</li>`).join("")}</ul>
    <div class="acts"><button class="btn main" type="button" data-act="apply">${go}</button><button class="btn" type="button" data-act="cancel">Cancel</button>${mods.length ? '<button class="btn quiet" type="button" data-act="files">Details</button>' : ""}</div>
    <div class="files" id="files" tabindex="0" role="region" aria-label="Details" hidden>${mods.map(filesOf).join("<br><br>")}</div></div></div>`);
  S.pending = then;
  waitForPicks();
  const first = "input:not(:checked, .field[value]), [data-wait] .btn, .btn.main:not(:disabled)"; // what it waits for, or the button that does it
  (sheet.querySelector(first) || sheet.querySelector("[data-act=cancel]")).focus();
}
const change = (...asked) => S.state === "unfinished" ? settle(true) : ask(...asked); // one change at a time (add.js)
const GOES = { addin: "AddIns", override: "packages/core/override/DAORework", ingame: "bin_ship" };
const filesOf = (m) => [`<b>${m.from}</b>`, ...Array.from({ length: parseInt(m.files) }, (_, i) => `${GOES[m.kind]}/${m.id}/part${i + 1}.${inGame(m) ? "dll" : "erf"}`.replaceAll("/", linux() ? "/" : "\\"))].join("<br>"); // every file it touches, made up
const picksFor = (m, all) => Object.keys(m.options || {}).filter((choice) => all || !m.pick[choice]).map((choice) => ({ m, choice }));
const pickFrom = ({ m, choice }) => `<fieldset class="choice" data-mod="${m.id}" data-of="${choice}"><legend>${choice}: pick one</legend>${m.options[choice].map((option) =>
  `<label class="radio"><input type="radio" name="${m.id}-${choice}" value="${option}" ${m.pick[choice] === option ? "checked" : ""}><span class="ring">${ink("radio-ring-iron", 20, "var(--groove)")}${ink("radio-dot", 8, "var(--heading)")}</span>${option}</label>`).join("")}</fieldset>`;
const picked = (set) => set.querySelector(":checked")?.value;
function waitForPicks() { sheet.querySelector("[data-act=apply]").disabled = [...sheet.querySelectorAll(".choice")].some((set) => !picked(set)) || !!sheet.querySelector("[data-wait]"); }
document.addEventListener("change", (e) => { if (e.target.closest(".choice")) waitForPicks(); });

/* A mod that runs inside the game (ADR-0033 section 3): Apply waits for this tick, every time. */
const inGame = (m) => m.kind === "ingame";
const trust = (mods, one) => mods.filter(inGame).map((m) => `<p class="warn" ${linux() ? "data-wait" : ""}>${icon("warning", "var(--warning)")}${one ? "This mod" : m.name} runs its own program inside the game, with the same access to your computer as you have. ${linux()
  ? "Nothing scans it for viruses on Linux, so DAORework leaves it off.</p>" // ADR-0033 section 2
  : `Your antivirus found nothing, but DAORework can't tell what it does.</p><div class="trust" data-wait>${tickLine(`trust-${m.id}`, "I trust this mod and where I got it")}</div>`}`).join("");
document.addEventListener("change", (e) => { const tick = e.target.closest(".trust"); if (!tick) return; tick.toggleAttribute("data-wait", !e.target.checked); waitForPicks(); });
const warnings = (mods, one) => mods.filter((m) => m.warn).map((m) => `<span class="warn">${one ? "" : `${m.name}: `}${m.warn}</span>`);
function preview(mods, on, then = () => turned(mods, on)) {
  const apart = on && mods.length > 1 ? mods.filter(inGame) : []; // each by its own switch (ADR-0033 section 3)
  const left = apart.length && `<span class="warn">Left out: ${inWords(apart.map((m) => m.name))}. A mod that runs inside the game is turned on by its own switch.</span>`;
  mods = mods.filter((m) => !apart.includes(m));
  if (!mods.length) { say(left); return; }
  const one = mods.length === 1, gains = on && gained(mods).trim().replace(" has ", " will have ");
  change(`${on ? "Turn on" : "Turn off"} ${one ? mods[0].name : `${mods.length} mods`}`,
    [on ? `Puts ${one ? mods[0].files.split(",")[0] : "their files"} into your game.` : `Takes ${one ? "its" : "their"} files back out of your game.`, ...(gains ? [gains] : []),
      ...(left ? [left] : []), ...(on ? warnings(mods, one) : []), "Nothing else in your game changes.", "You can undo it in History."],
    { mods, body: on ? trust(mods, one) : "", picks: on ? mods.flatMap((m) => picksFor(m)) : [], then });
}
function changeOptions(m) {
  const pick = { ...m.pick };
  change(`Options for ${m.name}`, ["Swaps the files that differ, and no others.", "You can undo it in History."],
    { mods: [m], picks: picksFor(m, true), then: () => { record(`Changed the options for ${m.name}`, { options: m, pick }); route(); say(`Changed the options for ${m.name}.`); } });
}
let opener; // what had the focus before the sheet, and has it back after
function openSheet(html) { keep(); if (!sheet.contains(document.activeElement)) opener = document.activeElement; sheet.innerHTML = html; hold(); }
function closeSheet() {
  S.pending = null;
  if (!sheet.firstChild) return;
  sheet.innerHTML = ""; hold();
  if (opener?.isConnected) opener.focus({ preventScroll: true });
}
function hold() { // only a sheet takes the mouse and keys while it's up, and nothing does while a change runs
  for (const el of app.children) el.inert = el !== sheet && (!!sheet.firstChild || (S.state === "applying" && el.id !== "banner"));
}
function dismiss() { // Escape, Cancel or a click outside: back to what was under it
  const drawer = sheet.querySelector(".drawer");
  closeSheet();
  if (drawer) location.hash = "#mods"; else if (location.hash.startsWith("#mod-")) route();
}
function apply() {
  const then = S.pending;
  for (const set of sheet.querySelectorAll(".choice")) MODS.find((m) => m.id === set.dataset.mod).pick[set.dataset.of] = picked(set);
  const form = sheet.firstElementChild; // what the sheet asked, for what comes next; a copy of it would lose a list's choice
  closeSheet(); then(form);
}
function turned(mods, on) {
  for (const m of mods) m.on = on;
  record(`${on ? "Turned on" : "Turned off"} ${mods.length === 1 ? mods[0].name : `${mods.length} mods`}`, { mods, on });
  S.selected.clear();
  if (on) S.order = order(S.order).filter((m) => !mods.includes(m)).map((m) => m.id); // they go last, so they win, as in the app
  S.lift = on && mods.length === 1 ? mods[0].id : null;  // a crest lifts once when its mod is turned on (ADR-0057 section 1)
  if (!/^#(mod|overlaps)/.test(location.hash)) location.hash = "#mods";
  route(); S.lift = null;
  const look = on && mods.filter(needsLook).length;
  say(`${on ? "Turned on" : "Turned off"} ${mods.length === 1 ? mods[0].name : `${mods.length} mods`}.${on ? gained(mods) : ""}${look && mods.length > 1 ? ` <a href="#mods" data-act="show-look">${look} need${look > 1 ? "" : "s"} a look.</a>` : ""}`);
}
