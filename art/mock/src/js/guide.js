/* The cozy guide, done by hand: each step's picture is the thing itself, and doing the step lights its lantern. */
const GUIDE = ["Find your game", "Add mods", "Turn them on", "Play"];
const DOWNLOADS = [
  { id: "g-cloaks", name: "Warm Cloaks", kind: "override", file: "Warm Cloaks.zip" },
  { id: "g-camp", name: "A Bigger Camp", kind: "addin", file: "A Bigger Camp.dazip" },
].map((m) => ({ ...m, on: false, adds: null, pics: [], from: m.file, files: "12 files, 8 MB" }));
let G;
function guideStart() { // as a player meets it the first time
  G = { step: 0, picked: null, shelf: new Set(), open: false, lit: null, lift: null };
  for (const m of DOWNLOADS) m.on = false;
}
const guideDone = (i) => [G.picked === "found", G.shelf.size > 0, DOWNLOADS.some((m) => m.on), G.open][i];
const onShelf = () => DOWNLOADS.filter((m) => G.shelf.has(m.id));

/* a step's lantern: dark until the step is done, then it lights, once, and stays lit */
function lantern(i) {
  const done = guideDone(i), fresh = G.lit === i;
  const art = ink("mark-shield-ready-lantern", 64, done ? "var(--success)" : "var(--text2)", { at: 40, clip: fresh ? "arrive" : "", held: !done });
  return `<li><button class="wick" type="button" data-act="guide-to" data-i="${i}" ${i === G.step ? 'aria-current="step"' : ""}>${art}<span>${GUIDE[i]}${done ? '<span class="sr">, done</span>' : ""}</span></button></li>`;
}
const PICTURES = [
  () => ink("place-no-game-found-yet-compass-on-a-map", 120, "var(--heading)", { at: 168 }),
  () => `<div class="shelf" data-drop="shelf">${ink("place-no-mods-yet-empty-bookcase", 120, "var(--heading)", { at: 168 })}${onShelf().map((m, i) => `<span class="spine" style="--i:${i}">${crest(m, 40, G.lift === m.id ? "arrive" : "", 30)}</span>`).join("")}</div>`,
  () => `<div class="hung">${(G.shelf.size ? onShelf() : DOWNLOADS).map((m) => `<span data-on="${m.on}">${crest(m, 40, G.lift === m.id ? "arrive" : "", 92)}</span>`).join("")}</div>`,
  () => `<button class="doors" type="button" data-act="guide-play" aria-label="Play">${ink(G.open ? "mark-shield-play-doors-flung-open" : "mark-shield-applying-doors-shut", 64, "var(--heading)", { at: 128, clip: G.lift === "doors" ? "arrive" : "" })}</button>`,
];
const choice = (key, title, words) => `<button class="pick" type="button" role="radio" aria-checked="${G.picked === key}" data-act="guide-pick" data-key="${key}"><b>${title}</b><span class="dim">${words}</span></button>`;
const BODIES = [
  () => `<p>DAORework found a copy on this computer. Is it the one you play?</p><div class="picks" role="radiogroup" aria-label="Your game">
    ${choice("found", "Dragon Age: Origins", "Steam, on drive D")}${choice("other", "Somewhere else", "Choose the folder yourself")}</div>
    ${G.picked === "other" ? '<p class="dim">Here the app asks for the folder.</p>' : ""}`,
  () => `<p>These are in your Downloads folder. Drag one onto the shelf, or press it. Your game doesn't change yet.</p><div class="picks">${DOWNLOADS.map((m) => {
    const in_ = G.shelf.has(m.id);
    return `<button class="pick" type="button" draggable="${!in_}" data-act="guide-add" data-id="${m.id}" ${in_ ? "disabled" : ""}><b>${m.name}</b><span class="dim">${in_ ? "✓ On your shelf" : m.file}</span></button>`;
  }).join("")}</div>`,
  () => G.shelf.size ? `<p>Flip a switch. You see what changes first, and you can undo it in History.</p>${onShelf().map((m) =>
    `<div class="flip"><b>${m.name}</b><button class="sw" type="button" role="switch" aria-checked="${m.on}" aria-label="${m.on ? "Turn off" : "Turn on"} ${m.name}" data-act="guide-flip" data-id="${m.id}"></button></div>`).join("")}`
    : `<p>Your shelf is empty. Add a mod first, or play the game as it comes.</p><button class="btn" type="button" data-act="guide-to" data-i="1">Add a mod</button>`,
  () => G.open ? "<p>Every change can be undone in History.</p>"
    : "<p>Press Play, or push the doors. If the game misbehaves, Find the problem mod tracks down the mod behind it.</p>",
];
function guideCard() {
  const i = G.step, done = guideDone(i), end = i === 3 && G.open;
  const next = end ? `<button class="btn main" type="button" data-act="guide-skip" data-next>Go to Home</button>`
    : i === 3 ? `<button class="btn main" type="button" data-act="guide-play" data-next>Play</button>`
    : `<button class="btn ${done ? "main" : ""}" type="button" data-act="guide-next" data-next>${done ? "Next" : "Not now"}</button>`;
  return `<section class="card guide" aria-label="The cozy guide">${frame("card")}<div class="guide-pic">${PICTURES[i]()}</div>
    <div class="hero-words" role="status"><div class="eyebrow">Step ${i + 1} of 4</div><h2>${end ? "You're set" : GUIDE[i]}</h2>${BODIES[i]()}
    <div class="guide-actions">${next}${end ? "" : '<button class="btn quiet" type="button" data-act="guide-skip">Skip the guide</button>'}</div></div>
    <ol class="wicks" aria-label="The guide's steps">${GUIDE.map((_, n) => lantern(n)).join("")}</ol></section>`;
}
/* Shows the guide again after a change: `lit` is the step it just finished, `lift` what moves in the picture. */
function guideShow(lit, lift) {
  const was = document.activeElement?.dataset;
  G.lit = lit; G.lift = lift; route(); G.lit = G.lift = null;
  const same = was?.act && view.querySelector(`[data-act="${was.act}"]${was.id ? `[data-id="${was.id}"]` : ""}${was.i ? `[data-i="${was.i}"]` : ""}:not(:disabled)`);
  (same || view.querySelector("[data-next]"))?.focus({ preventScroll: true });
}
function guideAdd(id) {
  if (G.shelf.has(id)) return;
  const first = !G.shelf.size; G.shelf.add(id);
  guideShow(first ? 1 : null, id);
}
const GUIDE_ACTS = {
  "guide-to": (t) => { G.step = +t.dataset.i; guideShow(); },
  "guide-next": () => { G.step++; guideShow(); },
  "guide-skip": () => showHome("ready"),
  "guide-pick": (t) => { const was = guideDone(0); G.picked = t.dataset.key; guideShow(!was && guideDone(0) ? 0 : null); },
  "guide-add": (t) => guideAdd(t.dataset.id),
  "guide-flip": (t) => {
    const m = DOWNLOADS.find((x) => x.id === t.dataset.id);
    preview([m], !m.on, () => { const was = guideDone(2); m.on = !m.on; guideShow(!was && m.on ? 2 : null, m.on ? m.id : null); });
  },
  "guide-play": () => { if (!G.open) { G.open = true; guideShow(3, "doors"); } },
};
document.addEventListener("dragstart", (e) => { if (e.target.dataset?.act === "guide-add") { e.dataTransfer.setData("text/plain", e.target.dataset.id); document.querySelector(".guide").toggleAttribute("data-dragging", true); } });
document.addEventListener("dragend", () => document.querySelector(".guide")?.removeAttribute("data-dragging"));
document.addEventListener("dragover", (e) => { if (e.target.closest("[data-drop]")) e.preventDefault(); });
document.addEventListener("drop", (e) => { if (e.target.closest("[data-drop=shelf]")) { e.preventDefault(); const id = e.dataTransfer.getData("text/plain"); if (DOWNLOADS.some((m) => m.id === id)) guideAdd(id); } });
guideStart();
