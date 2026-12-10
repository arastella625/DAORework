/* Settings: today's page in short, until M7 draws it. */
const card = (title, rows) => `<section class="card wal">${frame("card")}<h3>${title}</h3>${rows}</section>`;
const line = (art, title, words, end = "") => `<div class="row">${art}<div style="flex:1;min-width:0"><b>${title}</b><span class="dim">${words}</span></div>${end}</div>`;
const button = (words, more = "") => `<button class="btn" type="button" ${more}>${words}</button>`;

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
