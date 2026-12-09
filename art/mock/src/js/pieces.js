/* Pieces several tabs share. */
const sw = (m) => `<button class="sw" type="button" role="switch" aria-checked="${m.on}" aria-label="${m.on ? "Turn off" : "Turn on"} ${m.name}" data-act="toggle" data-id="${m.id}"></button>`;
function picBox(m, cls, i = 0) {
  if (!m.pics.length) return `<div class="pic ${cls}">${crest(m, 96)}</div>`;
  const p = picture(...m.pics[i]);
  return `<div class="pic ${cls}"><img class="blur" src="${p}" alt=""><img class="fg" src="${p}" alt="Picture from ${m.name}"></div>`;
}
const thumb = (m) => m.pics.length ? `<span class="thumb"><img src="${picture(...m.pics[0])}" alt=""></span>`
  : `<span class="thumb">${crest(m, 40, S.lift === m.id ? "arrive" : null)}</span>`;
const onCount = () => MODS.filter(m => m.on).length;
const back = () => `<a class="back" href="#mods">← Back to your mods</a>`;
