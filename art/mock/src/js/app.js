/* Which tab shows, what a click does, and the switches above the window. */
const VIEWS = { home: homeView, mods: modsView, overlaps: overlapsView, arrange: arrangeView, fixes: fixesView, saves: savesView, history: historyView, settings: settingsView };
const sameAs = (el) => Object.entries(el.dataset).map(([k, v]) => `[data-${k}="${v}"]`).join(""); // finds a control drawn again, by its data-*
function route() {
  const h = location.hash.slice(1) || "home", mod = h.startsWith("mod-") && MODS.find((m) => m.id === h.slice(4));
  const tab = h.startsWith("mod-") || h === "overlaps" || h === "arrange" ? "mods" : h;
  if (h !== "arrange") S.draft = null;
  for (const a of document.querySelectorAll("nav.tabs a")) a.toggleAttribute("aria-current", a.getAttribute("href") === `#${tab}`);
  for (const a of document.querySelectorAll("nav.tabs a[aria-current]")) a.setAttribute("aria-current", "page");
  drawBanner();
  document.querySelector(".play").disabled = FIRST.includes(S.state);
  const was = view.contains(document.activeElement) && sameAs(document.activeElement);
  view.innerHTML = (VIEWS[h] || VIEWS[tab] || homeView)();
  if (was) view.querySelector(`${was}:not(:disabled)`)?.focus({ preventScroll: true }); // the same control, drawn again
  if (mod && (!sheet.firstChild || sheet.querySelector(".drawer"))) aboutSheet(mod);
}
let moment; // what comes after a moment that passes on its own, as a change or a game starting does
function showHome(state) { choose("state", state); S.hall = 0; guideStart(); closeSheet(); clearTimeout(moment); if (state === "hall") lightHall(); if (state === "applying") then("applied", 6500); if ((location.hash || "#home") === "#home") route(); else location.hash = "#home"; }
function then(state, ms) { clearTimeout(moment); moment = setTimeout(() => { choose("state", state); route(); }, ms); } // wherever the player is by then

const BUTTONS = { // what Home's headline button does
  welcome: () => showHome("hall"), without: () => { location.hash = "#mods"; }, ready: () => { location.hash = "#mods"; }, applied: () => { location.hash = "#mods"; },
  first: () => ask("Take over 4 mods", ["They join your other mods, so you can turn them off or undo them.", "Your game plays as it does now.", "You can undo it in History."],
    { then: () => { record("Took over 4 mods that were already in your game", { state: "first" }); showHome("checking"); then("ready", 2200); } }),
  notready: () => { const m = MODS.find((x) => x.name === "DAO Lib"); if (m) m.on = true; showHome("ready"); },
};
const ACTS = {
  toggle: (t) => { const m = MODS.find((x) => x.id === t.dataset.id); preview([m], !m.on); },
  select: (t) => { t.checked ? S.selected.add(t.dataset.id) : S.selected.delete(t.dataset.id); route(); },
  batch: () => preview(ticked(), true),
  open: (t) => { location.hash = `#mod-${t.dataset.id}`; },
  apply, cancel: dismiss, options: (t) => changeOptions(MODS.find((m) => m.id === t.dataset.id)),
  "show-look": () => { S.show = "look"; S.filter = null; S.find = ""; route(); }, ...ARRANGE_ACTS,
  files: () => { const f = document.getElementById("files"); f.hidden = !f.hidden; },
  lead: (t) => { S.lead[t.dataset.id] = +t.dataset.i; route(); },
  as: (t) => { S.list = t.dataset.as; try { localStorage.setItem("mock-list", S.list); } catch (e) { /* private browsing */ } route(); },
  filter: (t) => { S.filter = S.filter === t.dataset.kind ? null : t.dataset.kind; route(); },
  ...GUIDE_ACTS, guide: () => showHome("guide"),
  ...FIRST_ACTS,
  hero: () => BUTTONS[S.state](),
  play: () => { if (S.state === "guide" && G.step === 3 && !G.open && view.querySelector(".guide")) { GUIDE_ACTS["guide-play"](); return; } playMoment(); },
  "undo-last": () => undoTo(0), "undo-to": (t) => undoTo(+t.dataset.i), ...FIX_ACTS, ...SAVE_ACTS,
  "own-starter": () => ownHeader(STARTER()),
  ...LOOK_ACTS, ...SETTINGS_ACTS, ...LATER_ACTS,
  nolink: (t, e) => e.preventDefault(),
};
document.addEventListener("click", (e) => {
  if (e.target.closest(".moment")) { skipMoment(); return; }
  if (e.target.matches(".sheet-back")) { dismiss(); return; }
  const t = e.target.closest("[data-act]");
  if (t) ACTS[t.dataset.act](t, e);
});
document.addEventListener("change", (e) => { if (e.target.dataset.choice) set(e.target.dataset.choice, e.target.value); });
document.addEventListener("keydown", (e) => {
  if (sheet.querySelector(".moment")) { e.preventDefault(); if (!e.repeat) skipMoment(); return; }
  if (e.key === "Escape" && sheet.firstChild) dismiss();
  if ((e.key === "Enter" || e.key === " ") && e.target.matches(".mrow, .mcard")) { e.preventDefault(); location.hash = `#mod-${e.target.dataset.id}`; }
});

/* A custom look: its two colours, and the rest mixed from them. */
function custom() {
  const heading = document.getElementById("c-tint").value, surface = document.getElementById("c-surface").value;
  const own = { heading, surface, raised: `color-mix(in srgb, ${surface} 80%, white)`, bg: `color-mix(in srgb, ${surface} 70%, black)`,
    border: `color-mix(in srgb, ${heading} 40%, ${surface})`, "border-strong": `color-mix(in srgb, ${heading} 60%, ${surface})`, metal: heading };
  for (const [k, v] of Object.entries(own)) S.look === "custom" ? app.style.setProperty(`--${k}`, v) : app.style.removeProperty(`--${k}`);
}
function set(key, value) {
  if (key === "look") { pickLook(value); return; }
  choose(key, value);
  if (key === "state") { showHome(value); return; }
  if (key === "library") { MODS = LIBRARIES[value]; S.selected.clear(); S.filter = null; S.find = S.msg = ""; S.show = "all"; S.order = []; S.draft = F.search = null; B.made = []; B.busy = false; clearTimeout(backing); HISTORY = past(); }
  if (key === "system" && linux()) { choose("game", "steam"); F.dxvk = false; HISTORY = HISTORY.filter(runsHere); } // Steam's copy is the one Linux runs (ADR-0031)
  if (key === "game" && value === "other") choose("system", "windows");
  if (key === "motion") S.shown = null; // as wear() does
  if (key === "library") closeSheet(); // its mod, or its change, may be gone
  dress(); route();
}
function dress() { // the window itself: its look, its size, and which of each mask's two sizes it draws
  app.dataset.look = S.look;
  document.getElementById("custom").hidden = S.look !== "custom";
  custom(); dressOwn();
  app.style.zoom = S.scale / 100;
  app.parentElement.toggleAttribute("data-zoomed", S.scale !== "100");
  app.dataset.dpi = S.scale / 100 * devicePixelRatio > 1 ? 2 : 1;
  drawShell(); dressHeader();
}
for (const [key, options] of Object.entries(CHOICES)) {
  const el = document.getElementById(key);
  el.innerHTML = Object.entries(options).map(([v, w]) => `<option value="${v}">${w}</option>`).join("");
  el.value = S[key];
  el.addEventListener("change", () => set(key, el.value));
}
for (const id of ["c-tint", "c-surface"]) document.getElementById(id).addEventListener("input", () => { dress(); route(); });
window.addEventListener("hashchange", (e) => {
  const from = new URL(e.oldURL).hash, mod = location.hash.startsWith("#mod-");
  S.beside = mod && from.startsWith("#mod-");
  kept = null; closeSheet(); route();
  if (location.hash === "#mods" && from.startsWith("#mod-")) view.querySelector(`:is(.mrow, .mcard)[data-id="${from.slice(5)}"]`)?.focus(); // the same place in the list
});
HISTORY = past(); dress(); route();
