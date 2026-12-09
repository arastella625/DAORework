/* The preview sheet, and the words after a change. */
let fadeTimer;
function say(text) {
  S.msg = text; const el = document.getElementById("msg");
  if (el) { el.dataset.fading = "false"; el.innerHTML = text; }
  clearTimeout(fadeTimer);
  fadeTimer = setTimeout(() => { S.msg = ""; const e = document.getElementById("msg"); if (e) e.dataset.fading = "true"; }, 7000);
}
function gained(mods) {
  const total = {}; let uncounted = false;
  for (const m of mods) {
    if (!m.adds) continue;
    if (m.adds.uncounted) uncounted = true;
    else for (const [k, n] of Object.entries(m.adds)) total[k] = (total[k] || 0) + n;
  }
  const parts = Object.entries(total).map(([k, n]) => `${n} more ${ADDW[k][1]}`);
  return parts.length ? ` Character creation has ${parts.join(" and ")}.` : uncounted ? " Adds to character creation." : "";
}
function preview(mods, on, then) { // then: what Apply does instead, as the guide's own switches have it
  const one = mods.length === 1;
  openSheet(`<div class="sheet-back"><div class="card sheet" role="dialog" aria-modal="true" aria-labelledby="sh">${frame("sheet")}
    <h3 id="sh">${on ? "Turn on" : "Turn off"} ${one ? mods[0].name : `${mods.length} mods`}</h3>
    <ul><li>${on ? `Puts ${one ? mods[0].files.split(",")[0] : "their files"} into your game.` : "Takes its files back out of your game."}</li><li>Nothing else in your game changes.</li><li>You can undo it in History.</li></ul>
    <div class="acts"><button class="btn main" type="button" data-act="apply">Apply</button><button class="btn" type="button" data-act="cancel">Cancel</button><button class="btn quiet" type="button" data-act="files">Details</button></div>
    <div class="files" id="files" hidden>${mods.map(m => m.from).join("<br>")}</div></div></div>`);
  S.pending = { mods, on, then };
  sheet.querySelector(".btn.main").focus();
}
let opener; // what had the focus before the sheet, and has it back after
function openSheet(html) { opener = document.activeElement; sheet.innerHTML = html; hold(); }
function closeSheet() {
  S.pending = null;
  if (!sheet.firstChild) return;
  sheet.innerHTML = ""; hold();
  if (opener?.isConnected) opener.focus({ preventScroll: true });
}
function hold() { // only a sheet takes the mouse and keys while it's up, and nothing does while a change runs
  for (const el of app.children) el.inert = el !== sheet && (!!sheet.firstChild || (S.state === "applying" && el.id !== "banner"));
}
function apply() {
  const { mods, on, then } = S.pending;
  if (then) { closeSheet(); then(); return; }
  for (const m of mods) m.on = on;
  closeSheet(); S.selected.clear();
  S.lift = on && mods.length === 1 ? mods[0].id : null;  // a crest lifts once when its mod is turned on (ADR-0057 section 1)
  if (!location.hash.startsWith("#mods")) location.hash = "#mods";
  route(); S.lift = null;
  say(mods.length === 1 ? `${on ? "Turned on" : "Turned off"} ${mods[0].name}.${on ? gained(mods) : ""}` : `Turned on ${mods.length} mods.${gained(mods)}`);
}
