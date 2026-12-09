/* Arrange (M3): which mod wins a file two of them change, as a list or as banners on a rail. Files and names are made up. */
const SHARED = [
  ["hf_har_ha5_0d.dds", "Additional Hairs (Part 1)", "Hair Pack"], ["hm_har_hb2_0n.dds", "Additional Hairs (Part 1)", "Hair Pack"],
  ["uh_eye_0d.dds", "Arr-presets", "Better Eyes - Silver"], ["hf_har_bld_0d.dds", "Ren Hairstyles", "More_Hairstyles", "HAIRSTYLE PACK NEW"],
  ["tre_brc_0d.dds", "Big Texture Pack", "Forest Retexture"], ["sky_day_0d.dds", "Better Skies", "Clouds Remade"],
];
function order(ids = S.draft || S.order) { // the override mods that are on; one never arranged goes last, so it wins
  const at = (m) => { const i = ids.indexOf(m.id); return i < 0 ? 1000 + MODS.indexOf(m) : i; };
  return MODS.filter((m) => m.kind === "override" && m.on).sort((a, b) => at(a) - at(b));
}
function shared(ids) { // each file more than one of them changes, and those mods; the last wins
  const all = order(ids);
  return SHARED.map(([file, ...names]) => ({ file, mods: all.filter((m) => names.includes(m.name)) })).filter((s) => s.mods.length > 1);
}
const toSettle = () => order().filter((m) => shared().some((s) => s.mods.includes(m)));
function standing(m) {
  const mine = shared().filter((s) => s.mods.includes(m)), wins = mine.filter((s) => s.mods.at(-1) === m).length;
  if (!mine.length) return "Shares nothing";
  return wins === mine.length ? `Wins ${wins} file${wins > 1 ? "s" : ""}` : wins ? `Wins ${wins} of ${mine.length} files` : `Gives way in ${mine.length} file${mine.length > 1 ? "s" : ""}`;
}
function moves(m, i, all, words) {
  const arrow = (by, label, sign) => `<button class="btn" type="button" data-act="move" data-id="${m.id}" data-by="${by}" aria-label="${label} ${m.name}" ${all[i + by] ? "" : "disabled"}>${sign}</button>`;
  return `<span class="moves">${arrow(-1, `Move ${words[0]}:`, words[1])}${arrow(1, `Move ${words[2]}:`, words[3])}</span>`;
}
const drag = (m) => `draggable="true" data-drag="${m.id}"`;
const ORDERS = {
  list: (all) => `<div class="list">${all.map((m, i) => `<div class="arow" ${drag(m)}><span class="grip dim" aria-hidden="true">☰</span>${thumb(m)}
    <div style="min-width:0"><div class="name">${m.name}</div><div class="sub">${standing(m)}</div></div>${moves(m, i, all, ["up", "▲", "down", "▼"])}</div>`).join("")}</div>`,
  banners: (all) => `<div class="rail">${all.map((m, i) => `<div class="hang" ${drag(m)}>${crest(m, 96)}<div class="name">${m.name}</div><div class="sub">${standing(m)}</div>${moves(m, i, all, ["left", "‹", "right", "›"])}</div>`).join("")}</div>`,
};
const wonBy = () => shared().map(({ file, mods }) => {
  const [won, ...over] = [...mods].reverse().map((m) => m.name);
  return `<div class="row">${ink("picture-one-wins-crossed-banners", 24, "var(--text2)")}<div class="grow"><b>${won} wins</b><span class="dim">over ${over.join(" and ")} · <code>${file}</code></span></div></div>`;
}).join("");
function arrangeView() {
  const settle = toSettle(), all = S.arrangeAll ? order() : settle, rest = order().length - settle.length;
  const last = S.arrange_as === "list" ? "the lower one wins" : "the one further right wins";
  const restWords = rest ? `<p class="dim">${rest === 1 ? "1 other mod shares" : `${rest} other mods share`} no files, so ${rest === 1 ? "its" : "their"} place makes no difference. <button class="btn quiet" type="button" data-act="arrange-all">${S.arrangeAll ? "Hide" : "Show"} ${rest === 1 ? "it" : "them"}</button></p>` : "";
  const head = `<div class="about-nav">${back()}</div><div class="about-head"><span class="titled">${ink("picture-arrange-pennants-on-a-rail", 48, "var(--text2)")}<h2>Arrange</h2></span></div>`;
  if (!all.length) return `${head}<section class="card">${frame("card")}${place("nothing-overlaps-two-keys-in-two-locks",
    `<p><b>Any order will do</b></p><p class="dim">No two of the mods that are on change the same file.</p>`)}${restWords}</section>`;
  return `${head}<section class="card">${frame("card")}<p class="lede">When two mods change the same file, ${last}. Drag a mod, or use its arrows. You'll see a preview before anything changes.</p>
      <div class="status" role="status" data-msg>${S.msg}</div>${draftBar()}${ORDERS[S.arrange_as](all)}${restWords}</section>
    <section class="card wal">${frame("card")}<h3>Files more than one mod changes</h3>${wonBy()}</section>`;
}
function changed() { // the files a new order gives to another mod
  const was = Object.fromEntries(shared(S.order).map((s) => [s.file, s.mods.at(-1)]));
  return shared().filter((s) => s.mods.at(-1) !== was[s.file]).map((s) => ({ file: s.file, now: s.mods.at(-1), was: was[s.file] }));
}
function draftBar() {
  if (!S.draft) return "";
  const n = changed().length;
  return `<div class="draft"><span><b>Not changed yet.</b> <span class="dim">${n ? `${n} file${n > 1 ? "s" : ""} would come from another mod.` : "Every file still comes from the same mod."}</span></span>
    <span class="acts"><button class="btn main" type="button" data-act="arrange-preview">Preview</button><button class="btn" type="button" data-act="arrange-undo">Put it back</button></span></div>`;
}
function moveTo(id, target, after) { // beside `target`, which may have mods between that don't show
  const ids = order().map((m) => m.id).filter((x) => x !== id);
  ids.splice(ids.indexOf(target) + after, 0, id);
  S.draft = ids.join() === order(S.order).map((m) => m.id).join() ? null : ids;
  route();
}
const ARRANGE_ACTS = {
  move: (t) => {
    const all = S.arrangeAll ? order() : toSettle(), by = +t.dataset.by, i = all.findIndex((m) => m.id === t.dataset.id);
    moveTo(t.dataset.id, all[i + by].id, by > 0);
    const again = [...view.querySelectorAll(`[data-act=move][data-id="${t.dataset.id}"]`)];
    (again.find((b) => +b.dataset.by === by && !b.disabled) || again.find((b) => !b.disabled))?.focus({ preventScroll: true });
  },
  "arrange-all": () => { S.arrangeAll = !S.arrangeAll; route(); },
  "arrange-undo": () => { S.draft = null; route(); },
  "arrange-preview": () => ask("Change the order", [...changed().map((c) => `<code>${c.file}</code> comes from <b>${c.now.name}</b>, not ${c.was.name}.`), "Nothing else in your game changes.", "You can undo it in History."],
    { then: () => { S.order = S.draft; S.draft = null; route(); say("Changed the order."); } }),
};
let dragged;
const over = (e) => dragged && e.target.closest?.(`[data-drag]:not([data-drag="${dragged}"])`);
const isAfter = (e, el) => { const r = el.getBoundingClientRect(); return S.arrange_as === "list" ? e.clientY > r.top + r.height / 2 : e.clientX > r.left + r.width / 2; };
const unmark = () => view.querySelectorAll("[data-drop-at]").forEach((el) => delete el.dataset.dropAt);
document.addEventListener("dragstart", (e) => { dragged = e.target.closest?.("[data-drag]")?.dataset.drag; if (dragged) e.dataTransfer.effectAllowed = "move"; });
document.addEventListener("dragend", () => { dragged = null; unmark(); });
document.addEventListener("dragover", (e) => { const el = over(e); if (!el) return; e.preventDefault(); unmark(); el.dataset.dropAt = isAfter(e, el) ? "after" : "before"; });
document.addEventListener("drop", (e) => { const el = over(e); if (!el) return; e.preventDefault(); moveTo(dragged, el.dataset.drag, isAfter(e, el)); });
