/* Fixes, Saves, History and Settings: today's pages in short, with the art made for them, until M4 to M7 draw each. */
const card = (title, rows) => `<section class="card wal">${frame("card")}<h3>${title}</h3>${rows}</section>`;
const line = (art, title, words, end = "") => `<div class="row">${art}<div style="flex:1;min-width:0"><b>${title}</b><span class="dim">${words}</span></div>${end}</div>`;
const button = (words, more = "") => `<button class="btn" type="button" ${more}>${words}</button>`;

function fixesView() {
  return card("Fixes", line("", "4 GB patch", "Lets the game use more memory. On.", button("Turn off"))
    + line("", "DXVK", "Smoother on new graphics cards. Off.", button("Preview")))
    + card("When something goes wrong", line("", "Find the problem mod", "If the game crashes, this finds the mod behind it in a few tries.", button("Find it")));
}
function savesView() {
  if (!MODS.length) return `<section class="card">${frame("card")}${place("no-backups-yet-blank-ledger",
    `<p><b>No backups yet</b></p><p class="dim">Back up your saves before you change your mods.</p><button class="btn main" type="button">Back up now</button>`)}</section>`;
  const scroll = ink("picture-a-backup-sealed-scroll", 24, "var(--text2)");
  return card("Backups", [["Today, 20:33", "41 MB"], ["Yesterday, 18:10", "40 MB"], ["1 December, 21:02", "38 MB"]]
    .map(([when, size]) => line(scroll, when, size, button("Restore"))).join(""));
}
const CHANGES = [["Turned on Hair Pack", "Today, 20:33"], ["Changed the order", "Yesterday, 18:10"], ["Turned off Better Lashes", "1 December, 21:02"]];
const barred = () => ink("mark-shield-applied-barred-door", 24, "var(--text2)");
function historyView() {
  return card("History", CHANGES.map(([what, when], i) =>
    line(`<span id="door${i}">${barred()}</span>`, what, when, button("Undo to here", `data-act="lift" data-i="${i}"`))).join(""));
}
function liftBar(i) { // the bar lifts off the doors (Art Pass 25's -undo clip), then this mock puts it back
  const el = document.getElementById(`door${i}`);
  el.innerHTML = ink("mark-shield-applying-doors-shut", 64, "var(--text2)", { clip: "undo", at: 24 });
  setTimeout(() => { el.innerHTML = barred(); }, 2600);
}
function lookCard(look) {
  return `<button class="tile look-tile" type="button" aria-pressed="${S.look === look}" data-act="look" data-look="${look}">
    <span class="look-pic" data-look="${look}">${backdrop(look, -140)}</span><b>${CHOICES.look[look]}</b></button>`;
}
function settingsView() {
  const choice = (key) => box(`<select class="field" data-choice="${key}" aria-label="${key}">${Object.entries(CHOICES[key]).map(([v, w]) => `<option value="${v}" ${S[key] === v ? "selected" : ""}>${w}</option>`).join("")}</select>`, true);
  return `<section class="card">${frame("card")}<h3>Look</h3><div class="tiles">${["witch", "blood", "fade", "korcari"].map(lookCard).join("")}</div></section>` + headerCard()
    + card("This window", line("", "Motion", "Whether pictures move.", choice("motion"))
      + line("", "The guide", "See the four steps to a first game again.", button("Show the guide again", 'data-act="guide"')));
}
