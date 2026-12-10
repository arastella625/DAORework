/* Settings' Look (M7): the four looks, one of your own (ADR-0017), a look for one profile, and the header (header.js). */
const LOOK_SAYS = { witch: "Violet and gold", blood: "Iron, leather and bronze", fade: "Cool lavender mist", korcari: "Plain, with no pictures" };
const ACCENTS = { "#8B5CF6": "Violet", "#B9A3FF": "Lavender", "#4F8A6E": "Green", "#3BA3D9": "Blue", "#A0703A": "Bronze", "#C9A227": "Gold" };
const SLIDES = { tint: ["Tint", 100, "%"], veil: ["Veil", 95, "%"], blur: ["Blur", 24, " px"] };
const lookName = (key) => key === "mine" ? clean(S.mine.name) || "My look" : CHOICES.look[key];
const looksNow = () => [...Object.keys(LOOK_SAYS), ...(S.mine ? ["mine"] : [])];

/* The selected profile's own look, or the one for everywhere */
function wear() {
  const key = S.looks[S.profile] || S.everywhere;
  S.worn = key; choose("look", key === "mine" ? S.mine.base : key);
  S.shown = null; // seen afresh, so the headline's clip plays in the new look
  dress(); route();
}
function pickLook(key) { if (S.looks[S.profile]) S.looks[S.profile] = key; else S.everywhere = key; wear(); }
const worn = () => S.worn === "mine" && S.mine;
const ours = (hex) => ({ accent: `oklch(from ${hex} clamp(.42, l, .56) c h)`, "on-accent": "#F6F2FB", "accent-text": `oklch(from ${hex} max(l, .8) c h)`, focus: `oklch(from ${hex} max(l, .8) c h)` });
function dressOwn() { // your look's accent over its base look's colours, and its picture behind the pages
  const m = worn(), behind = document.getElementById("behind");
  for (const [k, v] of Object.entries(ours(m?.accent || "#000"))) m?.accent ? app.style.setProperty(`--${k}`, v) : app.style.removeProperty(`--${k}`);
  behind.hidden = !m?.pic;
  if (!m?.pic) return;
  for (const k of Object.keys(SLIDES)) behind.style.setProperty(`--${k}`, k === "blur" ? `${m.blur}px` : m[k] / 100);
  const img = behind.firstElementChild;
  if (img.src !== m.pic) img.src = m.pic; // a slider dresses the window at each step
  img.style.objectFit = m.fill ? "cover" : "contain";
}

function lookTile(key) {
  const mine = key === "mine" && S.mine, base = mine ? mine.base : key;
  return `<button class="tile look-tile" type="button" aria-pressed="${S.worn === key}" data-act="look" data-look="${key}">
    <span class="look-pic" data-look="${base}">${mine && mine.pic ? `<img src="${mine.pic}" alt="">` : backdrop(base, -140)}</span><b>${lookName(key)}</b><span class="dim">${mine ? `From ${CHOICES.look[base]}` : LOOK_SAYS[key]}</span></button>`;
}
const choices = (of, now, name) => of.map((k) => `<option value="${k}" ${k === now ? "selected" : ""}>${name(k)}</option>`).join("");
function lookPart() {
  const forOne = box(`<select class="field" data-for="" aria-label="The look for ${clean(S.profile)}"><option value="">Same as the rest</option>${choices(looksNow(), S.looks[S.profile], lookName)}</select>`, true);
  return `<section class="card wal">${frame("card")}<h3>Look</h3><div class="tiles">${looksNow().map(lookTile).join("")}
      ${S.mine ? "" : '<button class="tile look-tile new" type="button" data-act="new-look"><b>Make your own</b><span class="dim">Your colour, and a picture of yours behind it</span></button>'}</div>
      ${line("", `A look for ${clean(S.profile)} alone`, "Switching to this profile changes the look too.", forOne)}</section>${worn() ? ownLook(S.mine) : ""}${headerCard()}`;
}
function ownLook(m) {
  const swatch = (hex, name) => `<button class="swatch" type="button" style="--c:${hex || "var(--heading)"}" aria-pressed="${m.accent === hex}" aria-label="${name}" title="${name}" data-act="accent" data-hex="${hex || ""}"></button>`;
  return `<section class="card wal own-look">${frame("card")}<div class="mods-head"><h3>Your look</h3><button class="btn quiet" type="button" data-act="drop-look">Delete it</button></div>
    <div class="pair"><label class="ask">Name ${box(`<input class="field" data-mine="name" maxlength="30" autocomplete="off" value="${clean(m.name)}">`)}</label>
      <label class="ask">Starts from ${box(`<select class="field" data-mine="base">${choices(Object.keys(LOOK_SAYS), m.base, lookName)}</select>`, true)}</label></div>
    <div class="row"><div class="grow"><b>Colour</b><span class="dim">${S.redNote ? "Red means danger here, so pick another." : "For buttons, links and what's picked. It's made lighter or darker until words on it are easy to read."}</span></div>
      <div class="swatches">${swatch(null, "The look's own")}${Object.entries(ACCENTS).map(([hex, name]) => swatch(hex, name)).join("")}<input type="color" data-mine="accent" value="${m.accent || "#8B5CF6"}" aria-label="Any colour"></div></div>
    ${m.pic ? "" : line("", "A picture behind the pages", "Any picture of yours. It's tinted and veiled so every word stays easy to read.", `${button("Try ours", 'data-act="try-picture"')}${pictureButton("Choose a picture")}`)}</section>${m.pic ? pictureCard(m) : ""}`;
}
const pictureButton = (words) => `<label class="btn file">${words}<input class="sr" type="file" data-mine="pic" accept="image/*"></label>`;
function pictureCard(m) {
  const slide = ([key, [name, max, unit]]) => `<label class="slide"><span>${name}</span><input type="range" data-slide="${key}" min="${key === "veil" ? m.floor : 0}" max="${max}" value="${m[key]}"><output>${m[key]}${unit}</output></label>`;
  return card("Your picture", `<div class="slides">${Object.entries(SLIDES).map(slide).join("")}</div>
    <p class="dim">${m.floor ? `The veil stays at ${m.floor}% or more, so every word stays easy to read.` : "It's dark enough for the words without a veil."}</p>
    <label class="tickline"><span class="ck"><input class="check" type="checkbox" data-mine="fill" ${m.fill ? "checked" : ""}>${ink("check-box-gilt", 20, "var(--groove)")}${ink("check-tick-gilt", 20, "var(--heading)").replace('class="', 'class="tick ')}</span>Fill the window, cropping its edges</label>
    <div class="acts">${pictureButton("Change it")}${button("Take it away", 'data-act="no-picture"')}</div>`);
}

/* The least veil that keeps the words at 4.5:1 over the picture's brightest parts (ADR-0017) */
async function measure(src) {
  const img = new Image(); img.src = src; await img.decode();
  const c = blank(64, 64), ctx = c.getContext("2d"); ctx.drawImage(img, 0, 0, 64, 64);
  const px = ctx.getImageData(0, 0, 64, 64).data, bg = token("--bg"), text = brightness(token("--text2"));
  for (let veil = 0; veil < 95; veil += 5) {
    const lights = [];
    for (let i = 0; i < px.length; i += 4) lights.push(brightness(bg.map((b, k) => b * veil / 100 + px[i + k] * (1 - veil / 100))));
    lights.sort((a, b) => a - b);
    if ((text + .05) / (lights[Math.floor(lights.length * .98)] + .05) >= 4.5) return veil;
  }
  return 95;
}
async function putPicture(src) {
  const m = S.mine;
  if (!m || !src) return;
  try { m.floor = await measure(src); } catch (e) { say("DAORework can't open that picture. Try a PNG or a JPEG."); return; }
  m.pic = src; m.veil = Math.max(m.veil, m.floor); dress();
  if (location.hash === "#settings") route();
}
const LAKE = () => `data:image/svg+xml,${encodeURIComponent(`<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1600 1000"><defs><linearGradient id="s" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#131a3a"/><stop offset=".55" stop-color="#4d5a94"/><stop offset=".62" stop-color="#c79a86"/></linearGradient><linearGradient id="w" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#a98a94"/><stop offset="1" stop-color="#141a35"/></linearGradient></defs><rect width="1600" height="1000" fill="url(#s)"/><circle cx="1180" cy="210" r="62" fill="#f2e8cf"/><path d="M0 620L220 400 400 540 640 330 900 560 1120 420 1330 560 1600 380V640H0Z" fill="#2b335e"/><path d="M0 640L300 520 560 620 820 540 1180 630 1600 520V660H0Z" fill="#1a2146"/><rect y="640" width="1600" height="360" fill="url(#w)"/><path d="M1110 660h140l-20 10h-100Zm-30 40h200l-30 12h-150Zm20 50h160l-30 12h-110Z" fill="#f2e8cf" opacity=".4"/></svg>`)}`;

const isRed = (hex) => { // ADR-0017's rule: red is kept for danger
  const [r, g, b] = [1, 3, 5].map((i) => parseInt(hex.slice(i, i + 2), 16) / 255), max = Math.max(r, g, b), d = max - Math.min(r, g, b);
  const hue = !d ? 0 : 60 * (max === r ? (g - b) / d + 6 : max === g ? (b - r) / d + 2 : (r - g) / d + 4) % 360, light = max - d / 2;
  return d > 0 && d / (1 - Math.abs(2 * light - 1)) >= .15 && (hue >= 330 || hue <= 20);
};
function accent(hex) { S.redNote = !!hex && isRed(hex); if (!S.redNote) S.mine.accent = hex; dress(); route(); }
const LOOK_ACTS = {
  look: (t) => pickLook(t.dataset.look), accent: (t) => accent(t.dataset.hex || null),
  "new-look": () => {
    S.redNote = false;
    S.mine = { name: "My look", base: LOOK_SAYS[S.look] ? S.look : "witch", accent: null, pic: null, floor: 0, tint: 30, veil: 45, blur: 3, fill: true };
    pickLook("mine"); view.querySelector("[data-mine=name]").select();
  },
  "try-picture": () => putPicture(LAKE()), "no-picture": () => { S.mine.pic = null; dress(); route(); },
  "drop-look": () => ask(`Delete ${lookName("mine")}`, [`Goes back to ${lookName(S.mine.base)}.`, "The picture you chose it from isn't touched."], { go: "Delete", then: () => {
    const { base } = S.mine; S.mine = null;
    for (const p of Object.keys(S.looks)) if (S.looks[p] === "mine") S.looks[p] = base;
    if (S.everywhere === "mine") S.everywhere = base;
    wear();
  } }),
};
function renamed() { // these words alone: drawing the page again here would swallow the click that left the field
  for (const el of view.querySelectorAll("[data-look=mine] b, [data-for] [value=mine]")) el.textContent = lookName("mine");
}
document.addEventListener("input", (e) => {
  const key = e.target.dataset.slide;
  if (!key) return;
  S.mine[key] = +e.target.value; e.target.nextElementSibling.value = S.mine[key] + SLIDES[key][2];
  dressOwn();
});
document.addEventListener("change", (e) => {
  const { dataset: d, value } = e.target;
  if ("for" in d) { if (value) S.looks[S.profile] = value; else delete S.looks[S.profile]; wear(); }
  if (d.mine === "name") { S.mine.name = value.trim() || "My look"; renamed(); }
  if (d.mine === "base") { S.mine.base = value; wear(); putPicture(S.mine.pic); } // its words' colours changed, so the least veil may have
  if (d.mine === "accent") accent(value);
  if (d.mine === "fill") { S.mine.fill = e.target.checked; dressOwn(); }
  if (d.mine === "pic" && e.target.files[0]) putPicture(URL.createObjectURL(e.target.files[0]));
});
