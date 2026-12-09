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
