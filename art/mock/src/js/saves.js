/* Saves (M5): the backups, and making one. */
const B = { made: [], busy: false, keep: "10", fresh: false };
const PAST_BACKUPS = [["Yesterday, 18:10", 14, "40 MB"], ["1 December, 21:02", 11, "38 MB"], ["28 November, 19:45", 9, "31 MB"]];
const backups = () => [...B.made, ...(MODS.length ? PAST_BACKUPS : [])].slice(0, B.keep);
const backUp = () => B.made.unshift(["Just now", 17, "44 MB"]);
function savesView() {
  const all = backups();
  if (!all.length && !B.busy) return `<section class="card">${frame("card")}${place("no-backups-yet-blank-ledger",
    `<p><b>No backups yet</b></p><p class="dim">Back up your saves before you change your mods.</p><button class="btn main" type="button" data-act="back-up">Back up now</button>`)}</section>`;
  const [title, words] = B.busy ? ["Backing up your saves", "You can carry on meanwhile."]
    : B.made.length ? ["Your saves are backed up", `All ${all[0][1]} of them, just now.`] : ["3 saves aren't backed up", "You've played since your last backup, yesterday at 18:10."];
  return `<div class="status" role="status" data-msg>${S.msg}</div>
    <section class="card hero" data-state="saves">${frame("card")}<div class="seat">${emblem("saves", 32, "var(--heading)", 64)}</div>
      <div><h2>${title}</h2><p>${words}</p>${B.busy ? '<div class="band quick" role="progressbar" aria-label="Backing up your saves"><span></span></div>' : '<button class="btn main" type="button" data-act="back-up">Back up now</button>'}</div></section>
    ${all.length ? backupsCard(all) : ""}`;
}
function backupsCard(all) {
  const keep = box(`<select class="field" data-keep aria-label="Keep the newest">${["5", "10", "25", "100"].map((n) => `<option ${n === B.keep ? "selected" : ""}>${n}</option>`).join("")}</select>`, true);
  return `<section class="card wal">${frame("card")}<div class="mods-head"><h3>Backups</h3><label class="dim keep">Keep the newest ${keep}</label></div>
    ${all.map(([when, saves, size], i) => `<div class="row" ${i === 0 && B.fresh && !still() ? 'data-fresh=""' : ""}>${ink("picture-a-backup-sealed-scroll", 24, "var(--text2)")}<div class="grow"><b>${when}</b><span class="dim">${saves} saves · ${size}</span></div>
      <button class="btn quiet" type="button" data-act="nothing">Open folder</button><button class="btn" type="button" data-act="restore" data-i="${i}">Restore</button></div>`).join("")}</section>`;
}
let backing;
const SAVE_ACTS = {
  "back-up": () => {
    B.busy = true; route();
    backing = setTimeout(() => { B.busy = false; backUp(); if (location.hash !== "#saves") return; B.fresh = true; route(); B.fresh = false; }, 1800);
  },
  restore: (t) => {
    const [when, saves] = backups()[+t.dataset.i];
    ask(`Restore your saves from ${when.charAt(0).toLowerCase() + when.slice(1)}`, ["Backs up your saves as they are now, first.", `Puts back the ${saves} saves from then. Newer ones stay.`, "Your mods don't change.", "You can undo it in History."],
      { then: () => { backUp(); record("Restored your saves", { kind: "saves" }); route(); say("Restored your saves."); } });
  },
};
document.addEventListener("change", (e) => { if ("keep" in e.target.dataset) { B.keep = e.target.value; route(); } });
