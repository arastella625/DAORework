/* Home (settled in M2). Each headline: its mark, the mark's colour, the words, and its button. */
const HEAD = {
  welcome: ["welcome-open-door", "var(--heading)", "Welcome", "DAORework looks after your Dragon Age: Origins mods. First, it needs to find your game.", "Find your game"],
  first: ["one-thing-first-signpost", "var(--accent-text)", "One thing first", "4 mods are already in your game. Take them over, and you can turn them off or undo them like any other.", "Take them over"],
  notready: ["needs-a-look-nail", "var(--warning)", "Not ready yet", "Upscaler Overlay needs DAO Lib to run inside the game, and DAO Lib is off.", "Turn on DAO Lib"],
  ready: ["ready-lantern", "var(--success)", "Ready to play", "", "See your mods"],
  without: ["without-your-mods-candle", "var(--text2)", "Ready to play, without your mods", "Your mods are all off, so the game starts as it came.", "Turn mods on"],
  applying: ["applying-doors-shut", "var(--heading)", "Making your changes", "The doors are shut while your mods go in.", null],
  applied: ["applied-barred-door", "var(--success)", "Done", "Your mods are in. You can undo this in History.", "See your mods"],
  playing: ["play-doors-flung-open", "var(--heading)", "Starting your game", "Have a good time in Ferelden.", null],
};
const FLAMES = ["ready", "without"]; // the two that burn on, once their clip has played (ADR-0057 section 2)
const GUIDE = [
  ["Find your game", "DAORework found Dragon Age: Origins in your Steam library. If that's the wrong copy, change it in Game folders.", "That's my game", "lantern"],
  ["Add mods", "Mods come as .dazip, .zip, .7z or .rar downloads, from sites such as Nexus Mods. Adding one keeps it ready here; your game doesn't change yet.", "Add mods", "satchel"],
  ["Turn them on", "Each change shows a preview first, and every change can be undone in History.", "Go to your mods", "candles"],
  ["Play", "Press Play when you're ready. If the game misbehaves, Find the problem mod tracks down the mod behind it.", "Play", "road"],
];
const DRAW = {
  lantern: '<path d="M60 20h40M70 20v-8h20v8M64 26h32l-4 52H68z"/><path d="M80 40c-8 10-5 20 0 24 5-4 8-14 0-24z"/><path d="M58 82h44M30 110c20-6 40 8 60 0s40-6 50 0"/><path d="M118 70l14-14 6 22z"/>',
  satchel: '<path d="M40 60h80v46H40z M40 60c0-12 80-12 80 0M70 60v-14h20v14"/><path d="M56 40l8-28M80 38V8M100 40l-6-28"/><path d="M52 12h24M70 8h20M88 12h20"/>',
  candles: '<path d="M44 108V58h18v50M98 108V48h18v60M30 108h100"/><path d="M53 50c-6-8-2-14 0-18 2 4 6 10 0 18z"/><path d="M107 40c-6-8-2-14 0-18 2 4 6 10 0 18z" stroke-dasharray="3 4"/><path d="M53 24v-6M44 30l-5-4M62 30l5-4"/>',
  road: '<path d="M20 110c30-20 50-40 60-80M140 110c-30-20-50-40-60-80"/><path d="M66 30V14h8v6h4v-6h8v16M62 30h36"/><path d="M80 110v-8M80 90v-8M80 70v-6"/><path d="M110 40l8-6 8 6M24 50l8-6 8 6"/>',
};
/* The first run: a lantern lights as each check passes (Art Pass 25). */
const HALL = ["unlit", "one-lit", "two-lit", "three-lit"];
const CHECKS = ["Your game", "Its documents folder", "Room for backups"];
function hallCard(fresh) {
  const done = S.hall === 3;
  return `<section class="card hero" data-state="hall">${frame("card")}${ink(`mark-hall-${HALL[S.hall]}`, 80, "var(--heading)", { clip: fresh && "arrive" })}
    <div><h2>${done ? "All set" : "Setting up"}</h2><p>${done ? "Everything DAORework needs is here." : "DAORework is looking for what it needs."}</p>
    <ul class="checks">${CHECKS.map((c, i) => `<li data-done="${i < S.hall}">${i < S.hall ? "✓ " : ""}${c}</li>`).join("")}</ul>
    <button class="btn main" type="button" data-act="hall">${done ? "Start the guide" : "Light the next one"}</button></div></section>`;
}
function guideCard() {
  const [h, p, b, d] = GUIDE[S.step];
  return `<section class="card guide" aria-label="The cozy guide">${frame("card")}
    <svg class="drawing" viewBox="0 0 160 120" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${DRAW[d]}</svg>
    <div class="hero-words"><div class="eyebrow">Step ${S.step + 1} of 4</div><h2>${h}</h2><p>${p}</p>
    <div class="guide-actions"><button class="btn main" type="button" data-act="guide-next">${b}</button><button class="btn quiet" type="button" data-act="guide-skip">Skip the guide</button></div>
    <ol class="steps">${GUIDE.map((g, i) => `<li ${i === S.step ? 'aria-current="step"' : ""} data-done="${i < S.step}">${i < S.step ? "✓ " : ""}${g[0]}</li>`).join("")}</ol></div></section>`;
}
function headlineCard(fresh) {
  const [mark, tint, h, p, b] = HEAD[S.state], flame = FLAMES.includes(S.state) ? "idle" : "";
  const words = S.state !== "ready" ? p : MODS.length ? `${onCount()} mods are on, and the game was checked a moment ago. Nothing needs you. Enjoy the game.`
    : "Your game is ready as it came. Add your first mod whenever you like.";
  return `<section class="card hero" data-state="${S.state}" aria-live="polite">${frame("card")}
    <div class="seat">${ink(`mark-shield-${mark}`, 64, tint, { clip: fresh ? "arrive" : flame, then: flame })}</div>
    <div><h2>${h}</h2><p>${words}</p>${b ? `<button class="btn main" type="button" data-act="hero">${b}</button>` : ""}</div></section>`;
}
function heroCard(fresh) {
  if (S.state === "guide") return guideCard();
  if (S.state === "hall") return hallCard(fresh);
  if (S.state === "nogame") return `<section class="card hero" data-state="nogame">${frame("card")}${place("no-game-found-yet-compass-on-a-map",
    `<h2>No game found yet</h2><p>Show DAORework where Dragon Age: Origins is, and it will remember.</p><button class="btn main" type="button">Choose the folder</button>`)}</section>`;
  if (S.state === "checking") return `<section class="card hero" data-state="checking">${frame("card")}<div class="seat"><svg class="hourglass" viewBox="0 0 64 64" fill="none" stroke="currentColor" stroke-width="3" stroke-linecap="round" aria-hidden="true"><g><path d="M18 8h28M18 56h28M22 8c0 14 20 16 20 24S22 42 22 56M42 8c0 14-20 16-20 24s20 10 20 24"/><path class="sand" d="M32 30v8"/></g></svg></div>
    <div><h2>Checking your game</h2><p>This takes a moment on a large install. You can carry on meanwhile.</p></div></section>`;
  return headlineCard(fresh);
}
function homeView() {
  const key = `${S.state}${S.state === "hall" ? S.hall : ""}`, fresh = S.shown !== key; // a clip plays when the headline changes, not each time Home shows
  S.shown = key;
  if (["hall", "nogame", "guide", "welcome"].includes(S.state)) return heroCard(fresh);
  const look = [
    S.state !== "notready" ? ["2 new downloads", "Two mods in your Downloads folder aren't added yet.", "Add them"] : ["Find the problem mod", "If the game crashes, this finds the mod behind it in a few tries.", "Find it"],
    ["Turn on the 4 GB patch", "The game can use only 2 GB of memory, which large mods and texture packs run out of.", "Preview"],
  ];
  return `<div class="home-top">${heroCard(fresh)}
    <section class="card last" aria-label="Last change">${frame("card")}<div class="eyebrow">Last change</div><p><b>Turned on Hair Pack</b><br><span class="dim">10 Nov, 20:33</span></p><button class="btn" type="button">Undo</button></section></div>
    <section class="card wal">${frame("card")}<h3>Worth a look</h3>${look.map(([b, p, a]) => `<div class="row"><div><b>${b}</b><span class="dim">${p}</span></div><button class="btn" type="button">${a}</button></div>`).join("")}</section>`;
}
