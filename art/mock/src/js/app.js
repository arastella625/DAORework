/* Which tab shows, what a click does, and the switches above the window. */
const VIEWS = { home: homeView, mods: modsView, overlaps: overlapsView, arrange: arrangeView, fixes: fixesView, saves: savesView, history: historyView, settings: settingsView };
function route() {
  const h = location.hash.slice(1) || "home", mod = h.startsWith("mod-") && MODS.find((m) => m.id === h.slice(4));
  const tab = h.startsWith("mod-") || h === "overlaps" || h === "arrange" ? "mods" : h;
  if (h !== "arrange") S.draft = null;
  for (const a of document.querySelectorAll("nav.tabs a")) a.toggleAttribute("aria-current", a.getAttribute("href") === `#${tab}`);
  for (const a of document.querySelectorAll("nav.tabs a[aria-current]")) a.setAttribute("aria-current", "page");
  drawBanner();
  const was = view.contains(document.activeElement) && Object.entries(document.activeElement.dataset).map(([k, v]) => `[data-${k}="${v}"]`).join("");
  const asSheet = mod && S.about_as === "sheet";
  view.innerHTML = asSheet ? modsView() : mod ? aboutView(mod) : (VIEWS[h] || VIEWS[tab] || homeView)();
  if (was) view.querySelector(`${was}:not(:disabled)`)?.focus({ preventScroll: true }); // the same control, drawn again
  if (asSheet && (!sheet.firstChild || sheet.querySelector(".drawer"))) aboutSheet(mod);
}
let moment; // what comes after a moment that passes on its own, as a change or a game starting does
function showHome(state) { choose("state", state); S.hall = 0; guideStart(); closeSheet(); clearTimeout(moment); if (state === "applying") then("applied", 6500); if ((location.hash || "#home") === "#home") route(); else location.hash = "#home"; }
function then(state, ms) { clearTimeout(moment); moment = setTimeout(() => { choose("state", state); route(); }, ms); } // wherever the player is by then

const BUTTONS = { // what Home's headline button does
  welcome: () => showHome("hall"), without: () => { location.hash = "#mods"; }, ready: () => { location.hash = "#mods"; }, applied: () => { location.hash = "#mods"; },
  first: () => { showHome("checking"); then("ready", 2200); },
  notready: () => { const m = MODS.find((x) => x.name === "DAO Lib"); if (m) m.on = true; showHome("ready"); },
};
const ACTS = {
  toggle: (t) => { const m = MODS.find((x) => x.id === t.dataset.id); preview([m], !m.on); },
  select: (t) => { t.checked ? S.selected.add(t.dataset.id) : S.selected.delete(t.dataset.id); route(); },
  batch: () => preview(MODS.filter((m) => S.selected.has(m.id) && !m.on), true),
  open: (t) => { location.hash = `#mod-${t.dataset.id}`; },
  apply, cancel: dismiss, options: (t) => changeOptions(MODS.find((m) => m.id === t.dataset.id)),
  "show-look": () => { S.show = "look"; route(); }, ...ARRANGE_ACTS,
  files: () => { const f = document.getElementById("files"); f.hidden = !f.hidden; },
  lead: (t) => { S.lead[t.dataset.id] = +t.dataset.i; route(); },
  as: (t) => { S.list = t.dataset.as; try { localStorage.setItem("mock-list", S.list); } catch (e) { /* private browsing */ } route(); },
  filter: (t) => { S.filter = S.filter === t.dataset.kind ? null : t.dataset.kind; route(); },
  ...GUIDE_ACTS, guide: () => showHome("guide"),
  hall: () => { if (S.hall < 3) { S.hall++; route(); } else showHome("guide"); },
  hero: () => BUTTONS[S.state](),
  play: () => { if (S.state === "guide" && G.step === 3 && !G.open && view.querySelector(".guide")) { GUIDE_ACTS["guide-play"](); return; } playMoment(); },
  "undo-last": undoLast,
  lift: (t) => liftBar(t.dataset.i),
  "own-starter": () => ownHeader(STARTER()),
  look: (t) => set("look", t.dataset.look),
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
  choose(key, value);
  if (S.undone && (key === "state" || key === "library")) { S.undone.on = true; S.undone = null; }
  if (key === "state") { showHome(value); return; }
  if (key === "library") { MODS = LIBRARIES[value]; S.selected.clear(); S.filter = null; S.find = S.msg = ""; S.show = "all"; S.order = []; S.draft = null; }
  if (key === "look" || key === "motion") S.shown = null;  // seen afresh, so the headline's clip plays in the new look
  dress(); route();
}
function dress() { // the window itself: its look, its size, and which of each mask's two sizes it draws
  app.dataset.look = S.look;
  document.getElementById("custom").hidden = S.look !== "custom";
  custom();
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
  closeSheet(); route();
  if (mod && S.about_as === "page") app.scrollIntoView({ block: "nearest" });
  if (location.hash === "#mods" && from.startsWith("#mod-")) view.querySelector(`:is(.mrow, .mcard)[data-id="${from.slice(5)}"]`)?.focus(); // the same place in the list
});
dress(); route();
