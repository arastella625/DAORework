/* Your own header: a picture made in Aseprite, or any PNG or GIF, behind the header in place of the look's backdrop.
   A layer named far, near or air drifts at that layer's pace and repeats; any other stays in the middle. It keeps
   ADR-0058's rules: it holds still while a clip plays or motion is off, and it's faded behind the words until they read. */
const HEADER = { look: "The look's own", own: "Your own", none: "Nothing" }, COLOURS = { own: "The picture's own", look: "The look's" };
const ownArt = () => S.header === "own" && S.own && S.look !== "korcari";
const STARTER = () => new File([Uint8Array.from(atob(STARTER_FILE), (c) => c.charCodeAt(0))], "header-starter.aseprite");

async function ownHeader(file) {
  try { const art = await readPicture(file); S.own = { ...art, name: file.name }; S.header = "own"; S.ownError = ""; } catch (e) { S.ownError = e.message; }
  dress(); route();
}
function tinted(frame) { // the look's heading colour, with the picture's greys over it in hard light, as our own art is
  const c = blank(frame.width, frame.height), ctx = c.getContext("2d");
  ctx.fillStyle = getComputedStyle(app).getPropertyValue("--heading"); ctx.fillRect(0, 0, c.width, c.height);
  ctx.globalCompositeOperation = "hard-light"; ctx.filter = "grayscale(1)"; ctx.drawImage(frame, 0, 0);
  ctx.filter = "none"; ctx.globalCompositeOperation = "destination-in"; ctx.drawImage(frame, 0, 0);
  return c;
}
let own = null; // what's being drawn: its canvas, and the frames in the chosen colours
function dressHeader() {
  const drop = document.getElementById("drop");
  own = null;
  if (!ownArt()) { drop.innerHTML = S.header === "none" ? "" : backdrop(backdropOf(S.look)); moveHeader(); return; }
  drop.innerHTML = '<canvas class="own"></canvas>';
  const paint = S.colours === "look" ? tinted : (f) => f;
  own = { canvas: drop.firstChild, zoom: Math.max(1, Math.floor(64 / S.own.height)),
    layers: S.own.layers.map((l) => ({ speed: SPEED[l.name] || 0, frames: l.frames.map((f) => f && paint(f)) })) };
  S.strength = readable();
  const words = document.querySelector(".hdr label"), end = words.offsetLeft + words.offsetWidth + 10;
  if (S.strength < 1) own.canvas.style.mask = `linear-gradient(90deg, rgb(0 0 0 / ${S.strength}) ${end}px, #000 ${end + 90}px)`;
  moveHeader();
}
function paintHeader(seconds) {
  if (!own) return;
  const { times } = S.own;
  let ms = seconds * 1000 % times.reduce((a, b) => a + b), f = 0;
  while (ms >= times[f]) ms -= times[f++];
  paintFrame(f, seconds);
}
function paintFrame(f, seconds) {
  const { canvas, zoom } = own, { width, height } = S.own;
  const room = Math.ceil(document.getElementById("drop").clientWidth / zoom);
  if (canvas.width !== room || canvas.height !== height) { canvas.width = room; canvas.height = height; canvas.style.width = `${room * zoom}px`; canvas.style.height = `${height * zoom}px`; }
  const ctx = canvas.getContext("2d");
  ctx.clearRect(0, 0, room, height);
  for (const { speed, frames } of own.layers) {
    const art = frames[f];
    if (!art) continue;
    if (!speed) { ctx.drawImage(art, Math.round((room - width) / 2), 0); continue; }
    for (let x = -Math.round(seconds * speed / zoom) % width; x < room; x += width) ctx.drawImage(art, x, 0);
  }
}
const brightness = (rgb) => rgb.map((v) => (v /= 255) <= .04045 ? v / 12.92 : ((v + .055) / 1.055) ** 2.4).reduce((sum, v, i) => sum + v * [.2126, .7152, .0722][i], 0);
const token = (name) => { const c = blank(1, 1).getContext("2d"); c.fillStyle = getComputedStyle(app).getPropertyValue(name).trim(); c.fillRect(0, 0, 1, 1); return [...c.getImageData(0, 0, 1, 1).data].slice(0, 3); };
const reads = (text, lights) => (text + .05) / (lights.sort((a, b) => a - b)[Math.floor(lights.length * .98)] + .05) >= 4.5; // over all but its brightest specks
/* How strongly to draw it behind the header's words: full, or as faint as keeps them at 4.5:1 over its brightest parts,
   in its brightest frame. */
function readable() {
  const surface = token("--surface"), text = brightness(token("--text2")), { canvas } = own;
  const readsAt = (px, strength) => {
    const lights = [], step = 4 * Math.ceil(px.length * S.own.times.length / 400000);
    for (let i = 0; i < px.length; i += step) { const a = px[i + 3] / 255 * strength; lights.push(brightness(surface.map((s, k) => s * (1 - a) + px[i + k] * a))); }
    return reads(text, lights);
  };
  let strength = 1;
  for (let f = 0; f < S.own.times.length; f++) {
    paintFrame(f, 0);
    const px = canvas.getContext("2d").getImageData(0, 0, canvas.width, canvas.height).data;
    while (strength > .1 && !readsAt(px, strength)) strength = +(strength - .05).toFixed(2);
  }
  return strength;
}

function headerCard() { // in Settings, under the looks
  const pick = (key, offer) => box(`<select class="field" data-own="${key}" aria-label="${key === "header" ? "Behind the header" : "Colours"}">${Object.entries(offer).map(([v, w]) => `<option value="${v}" ${S[key] === v ? "selected" : ""}>${w}</option>`).join("")}</select>`, true);
  const a = S.own, about = a ? `${a.width} by ${a.height}, ${a.times.length} frame${a.times.length > 1 ? "s" : ""}, ${a.layers.length} layer${a.layers.length > 1 ? "s" : ""}.${S.strength < 1 ? " Fainter behind the words, so they stay easy to read." : ""}`
    : "An Aseprite file, a GIF or a PNG, up to 64 pixels tall.";
  const rows = S.header !== "own" ? "" : `<div class="row own-drop" data-drop="header"><div style="flex:1;min-width:0"><b>${a ? clean(a.name) : "Drop your picture here"}</b><span class="dim">${about}</span>
      ${S.ownError ? `<span class="own-error" role="alert">${clean(S.ownError)}</span>` : ""}</div>
      <label class="btn">${a ? "Change it" : "Choose a file"}<input class="sr" type="file" id="own-file" accept=".aseprite,.ase,.gif,.png"></label></div>
    ${line("", "Colours", "As you painted it, or in your look's colour.", pick("colours", COLOURS))}
    ${line("", "New to this?", "Start from ours: a boat on a night lake. Open it in Aseprite and paint over it. Layers named far, near or air drift past; any other stays in the middle.",
      `${button("Try it", 'data-act="own-starter"')}<a class="btn" download="header-starter.aseprite" href="data:application/octet-stream;base64,${STARTER_FILE}">Save it</a>`)}`;
  const note = S.look === "korcari" ? "Korcari keeps its header plain." : "The scene at the top of the window.";
  return card("Header", line("", "Behind the header", note, pick("header", HEADER)) + rows);
}
document.addEventListener("change", (e) => {
  if (e.target.id === "own-file" && e.target.files[0]) ownHeader(e.target.files[0]);
  if (e.target.dataset.own) { S[e.target.dataset.own] = e.target.value; dress(); route(); }
});
document.addEventListener("drop", (e) => { if (e.target.closest("[data-drop=header]") && e.dataTransfer.files[0]) { e.preventDefault(); ownHeader(e.dataTransfer.files[0]); } });
window.addEventListener("resize", () => paintHeader(drift.seconds));
