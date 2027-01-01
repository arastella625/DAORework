/* History (M6): every change, newest first, its doors barred until it's undone. */
let HISTORY = [];
const KINDS = { all: "Everything", mods: "Mods", fixes: "Fixes", saves: "Saves" };
const runsHere = (e) => !linux() || e.fix !== "dxvk";
function past() { // made up, from the mods this library has
  const on = MODS.find((m) => m.name === "Hair Pack") || MODS.find((m) => m.on), off = MODS.find((m) => !m.on && !m.warn);
  if (!on || !off) return [];
  return [
    { day: "Today", time: "20:33", what: `Turned on ${on.name}`, mods: [on], on: true },
    { day: "Yesterday", time: "18:04", what: "Changed the order" },
    { day: "Yesterday", time: "17:50", what: "Turned off DXVK", kind: "fixes", fix: "dxvk", on: false },
    { day: "1 December", time: "21:02", what: `Turned off ${off.name}`, mods: [off], on: false },
    { day: "28 November", time: "19:45", what: "Took over 4 mods that were already in your game" },
  ].filter(runsHere).map((e) => ({ kind: "mods", ...e }));
}
function record(what, change = {}) { HISTORY.unshift({ day: "Today", time: "Just now", what, kind: "mods", ...change }); }
function undo(e) {
  e.undone = true;
  for (const m of e.mods || []) m.on = !e.on;
  for (const [m, on] of e.was || []) m.on = on; // a set
  if (e.fix) F[e.fix] = !e.on;
  if (e.options) e.options.pick = e.pick;
  if (e.order) S.order = e.order;
  if ("search" in e) F.search = e.search;
  if (e.state) { clearTimeout(moment); choose("state", e.state); } // what Home said before
}
const barred = () => ink("mark-shield-applied-barred-door", 24, "var(--text2)");
const unbarred = (clip) => ink("mark-shield-applying-doors-shut", 64, "var(--text2)", { at: 24, clip });
function historyRow(e) {
  const i = HISTORY.indexOf(e), newest = HISTORY.findIndex((x) => x.kind === e.kind && !x.undone) === i;
  const button = e.undone ? "" : `<button class="btn" type="button" data-act="undo-to" data-i="${i}">${newest ? `${icon("undo")}Undo` : "Undo to here"}</button>`;
  return `<div class="hrow" data-kind="${e.kind}" ${e.undone ? 'data-undone=""' : ""}><span class="node" id="door${i}">${e.undone ? unbarred() : barred()}</span>
    <div class="grow"><b>${e.what}</b><span class="dim">${e.time}${e.undone ? " · Undone" : ""}</span></div>${button}</div>`;
}
function historyView() {
  if (!HISTORY.length) return `<section class="card">${frame("card")}<p><b>No changes yet</b></p><p class="dim">When you turn a mod or fix on or off, it shows here.</p></section>`;
  const list = HISTORY.filter((e) => S.kind === "all" || e.kind === S.kind);
  const rows = list.map((e, n) => (e.day !== list[n - 1]?.day ? `<div class="day eyebrow">${e.day}</div>` : "") + historyRow(e)).join("");
  return `<section class="card">${frame("card")}<div class="mods-head"><h3>History</h3><label class="dim">Show ${dropdown("kind", "Show", KINDS)}</label></div>
    <div class="status" role="status" data-msg>${S.msg}</div><div class="hlist">${rows || '<p class="dim">No changes like that yet.</p>'}</div></section>`;
}
function undoTo(i, title) { // this change and every later one of its kind, newest first: mods, fixes and saves each keep their own
  if (S.state === "unfinished") { settle(false); return; } // one change at a time
  const kind = HISTORY[i].kind, list = HISTORY.slice(0, i + 1).filter((e) => e.kind === kind && !e.undone);
  const rest = { mods: "Your fixes and saves don't change.", fixes: "Your mods and saves don't change.", saves: "Your mods and fixes don't change." }[kind];
  ask(title || (list.length === 1 ? `Undo: ${list[0].what}` : `Undo ${list.length} changes`),
    [...(list.length > 1 || title ? list.map((e) => `Undoes <b>${e.what}</b>.`) : ["Puts it back as it was before."]), rest], { then: () => liftBars(list) });
}
function liftBars(list) { // the bars lift one after another (Art Pass 25's -undo clip), and then it's done
  const done = () => {
    app.inert = false; list.forEach(undo);
    S.lift = "doors"; route(); S.lift = null;
    say(list.length === 1 ? `Undone: ${list[0].what}.` : `Undid ${list.length} changes.`);
  };
  if (still() || location.hash !== "#history") { done(); return; }
  app.inert = true; // until they're all up
  list.forEach((e, n) => setTimeout(() => { const el = document.getElementById(`door${HISTORY.indexOf(e)}`); if (el) el.innerHTML = unbarred("undo"); }, n * 260));
  setTimeout(done, list.length * 260 + 1400);
}
