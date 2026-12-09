/* ART: each mask's width and height in pixels at 100%, and its frames if it's a strip. build_mock.py writes it, and a
   .m-<mask> class for each, so a picture is in the page once however often it's drawn. */
const still = () => S.look === "korcari" || S.motion === "off"
  || (S.motion === "follow" && matchMedia("(prefers-reduced-motion: reduce)").matches);

/* One piece of art: `name` at `size`, in `tint`. opts.clip plays its strip ("arrive", "idle" or "undo") if motion is on;
   opts.then is what follows a clip that ends. opts.at draws it at another size,
   and opts.held is its arrive strip's first frame, such as a lantern not yet lit. Korcari has the bare mark, flat, or
   nothing: "" if there's none. */
function ink(name, size, tint, opts = {}) {
  const flat = S.look === "korcari", key = `${name}${flat ? "-bare" : ""}-${size}`, art = ART[key];
  if (!art) return "";
  const strip = !still() && opts.clip && `${name}-${size}-${opts.clip}`, frames = strip && ART[strip];
  const h = opts.at || art[1], w = h * art[0] / art[1];
  const box = `--w:${w}px;--h:${h}px;--t:${tint}`, hi = h > art[1] ? "hi " : ""; // drawn larger, it takes the 2x mask
  const dark = !flat && opts.held && ART[`${name}-${size}-arrive`];
  if (dark) return `<i class="ink ${hi}m-${name}-${size}-arrive" style="${box};--bw:${dark[2] * w}px" aria-hidden="true"></i>`;
  if (!frames) return `<i class="ink ${hi}${flat ? "flat " : ""}m-${key}" style="${box}" aria-hidden="true"></i>`;
  const data = `data-name="${name}" data-size="${size}" data-tint="${tint}" data-then="${opts.then || ""}" data-at="${opts.at || ""}"`;
  return `<i class="ink ${hi}clip ${opts.clip} m-${strip}" style="${box};--n:${frames[2]};--k:${frames[2] - 1}" ${data} aria-hidden="true"></i>`;
}
document.addEventListener("animationend", (e) => { // a clip that ends is its still again, or the loop that follows it
  if (!e.target.matches(".ink.arrive, .ink.undo")) return;
  const { name, size, tint, then, at } = e.target.dataset;
  e.target.outerHTML = ink(name, size, tint, { clip: then, at: +at || 0 });
});
const frame = (kind) => `<i class="fr fr-${kind} m-frame-${kind}-${kind === "sheet" ? 24 : 16}" aria-hidden="true"></i>`;
const divider = () => `<div class="divider" aria-hidden="true"><i class="ink rule m-divider-rule-12"></i><i class="ink m-divider-knot-12"></i><i class="ink rule m-divider-rule-12"></i></div>`;
const place = (name, words) => `<div class="place">${ink(`place-${name}`, 120, "var(--text2)")}${words}</div>`;

/* The backdrop (ADR-0058): each layer's colour and strength, and how fast it drifts, in pixels a second. A custom look
   takes its base look's. */
const LAYERS = {
  witch: [["far", "--accent2", .18], ["air", "--text2", .22], ["near", "--bg", .7]],
  blood: [["far", "--accent-text", .6], ["air", "--accent-text", .9], ["near", "--bg", .8]],
  fade: [["far", "--border", .6], ["air", "--accent-text", .6], ["near", "--bg", .8]],
};
const SPEED = { far: 2, near: 4, air: 6 };
const backdropOf = (look) => look === "custom" ? "witch" : look;
function backdrop(look, at = 0) {
  return (LAYERS[look] || []).map(([layer, colour, strength]) => {
    const embers = look === "blood" && layer === "air";
    return `<i class="ink ${embers ? "embers " : ""}m-backdrop-${look}-${layer}-64" data-layer="${layer}" style="--t:var(${colour});opacity:${strength};--x:${at}px"></i>`;
  }).join("");
}
const drift = { seconds: 0, pace: 0, last: performance.now() };
setInterval(() => { // it's the one loop on screen: it eases to a stop while anything else plays, then drifts on
  const now = performance.now(), dt = Math.min(.1, (now - drift.last) / 1000); drift.last = now;
  if (still()) { if (!drift.seconds) return; drift.seconds = drift.pace = 0; } else {
    const want = document.querySelector("#app .ink.clip") ? 0 : 1;
    drift.pace += Math.max(-dt * 2, Math.min(dt * 2, want - drift.pace));
    if (!drift.pace) return;
    drift.seconds += dt * drift.pace;
  }
  moveHeader();
}, 33);
function moveHeader() {
  paintHeader(drift.seconds);
  for (const el of document.querySelectorAll("#drop .ink")) {
    const embers = el.classList.contains("embers"), px = drift.seconds * SPEED[el.dataset.layer];
    el.style.setProperty("--x", `${embers ? px / 4 : -px}px`);
    if (embers) el.style.setProperty("--y", `${-px}px`);
  }
}
