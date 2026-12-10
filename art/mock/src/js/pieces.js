/* Pieces several tabs share. */
const sw = (m, act = "toggle") => `<button class="sw" type="button" role="switch" aria-checked="${m.on}" aria-label="${m.on ? "Turn off" : "Turn on"} ${m.name}" data-act="${act}" data-id="${m.id}">${ink("switch-groove-gilt", 26, "var(--groove)")}${ink("switch-knob-gilt", 18, "var(--knob)")}</button>`;
const box = (field, drops, style = "") => `<span class="box" style="${style}">${field}${drops ? `<span class="chev" aria-hidden="true">${ink("chevron-gilt", 10, "var(--heading)") || "▾"}</span>` : ""}</span>`;
function picBox(m, cls, i = 0) {
  if (!m.pics.length) return `<div class="pic ${cls}">${crest(m, 96)}</div>`;
  const p = picture(...m.pics[i]);
  return `<div class="pic ${cls}"><img class="blur" src="${p}" alt=""><img class="fg" src="${p}" alt="Picture from ${m.name}"></div>`;
}
const thumb = (m) => m.pics.length ? `<span class="thumb"><img src="${picture(...m.pics[0])}" alt=""></span>`
  : `<span class="thumb">${crest(m, 40, S.lift === m.id ? "arrive" : null)}</span>`;
const onCount = () => MODS.filter(m => m.on).length;
const back = () => `<a class="back" href="#mods">← Back to your mods</a>`;
const card = (title, rows) => `<section class="card wal">${frame("card")}<h3>${title}</h3>${rows}</section>`;
const line = (art, title, words, end = "") => `<div class="row">${art}<div class="grow"><b>${title}</b><span class="dim">${words}</span></div>${end}</div>`;
const button = (words, more = "") => `<button class="btn" type="button" ${more}>${words}</button>`;
