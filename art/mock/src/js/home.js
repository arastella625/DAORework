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
    <div class="seat" style="--seat:${+S.mark_size + 12}px">${ink(`mark-shield-${mark}`, 64, tint, { clip: fresh ? "arrive" : flame, then: flame, at: +S.mark_size })}</div>
    <div><h2>${h}</h2><p>${words}</p>${b ? `<button class="btn main" type="button" data-act="hero">${b}</button>` : ""}</div></section>`;
}
function heroCard(fresh) {
  if (S.state === "guide") return guideCard();
  if (S.state === "hall") return hallCard(fresh);
  if (S.state === "nogame") return `<section class="card hero" data-state="nogame">${frame("card")}${place("no-game-found-yet-compass-on-a-map",
    `<h2>No game found yet</h2><p>Show DAORework where Dragon Age: Origins is, and it will remember.</p><button class="btn main" type="button">Choose the folder</button>`)}</section>`;
  if (S.state === "checking") return `<section class="card hero" data-state="checking">${frame("card")}<div class="seat">${emblem("history", 32, "var(--heading)", 52)}</div>
    <div><h2>Checking your game</h2><p>This takes a moment on a large install. You can carry on meanwhile.</p><div class="band" role="progressbar" aria-label="Checking your game"><span></span></div></div></section>`;
  return headlineCard(fresh);
}
function homeView() {
  const key = `${S.state}${S.state === "hall" ? S.hall : ""}`, fresh = S.shown !== key; // a clip plays when the headline changes, not each time Home shows
  S.shown = key;
  if (["hall", "nogame", "guide", "welcome"].includes(S.state)) return heroCard(fresh);
  const look = [
    S.state !== "notready" ? ["icon-folder", "--text2", "2 new downloads", "Two mods in your Downloads folder aren't added yet.", "Add them"]
      : ["icon-search", "--text2", "Find the problem mod", "If the game crashes, this finds the mod behind it in a few tries.", "Find it"],
    ["icon-info", "--accent-text", "Turn on the 4 GB patch", "The game can use only 2 GB of memory, which large mods and texture packs run out of.", "Preview"],
  ];
  return `<div class="${MODS.length ? "home-top" : ""}">${heroCard(fresh)}${MODS.length ? lastCard() : ""}</div>
    <section class="card wal">${frame("card")}<h3>Worth a look</h3>${look.map(([pic, tint, b, p, a]) => `<div class="row">${ink(pic, 20, `var(${tint})`)}<div class="grow"><b>${b}</b><span class="dim">${p}</span></div><button class="btn" type="button">${a}</button></div>`).join("")}</section>`;
}
/* The last change, and its undo: the bar lifts off the doors once it's undone. */
const lastMod = () => MODS.find((m) => m.name === "Hair Pack") || MODS.find((m) => m.on) || MODS[0];
function lastCard() {
  const m = lastMod(), fresh = S.undone === "now";
  if (S.undone) S.undone = "then";
  return `<section class="card last" aria-label="Last change">${frame("card")}<div class="eyebrow">Last change</div>
    <div class="what">${S.undone ? ink("mark-shield-applying-doors-shut", 64, "var(--text2)", { at: 46, clip: fresh ? "undo" : "" }) : thumb(m)}
    <p><b>${S.undone ? `Undone. ${m.name} is off again.` : `Turned on ${m.name}`}</b><br><span class="dim">${S.undone ? "A moment ago" : "10 Nov, 20:33"}</span></p></div>
    ${S.undone ? '<a class="btn" href="#history">See History</a>' : `<button class="btn" type="button" data-act="undo-last">${ink("icon-undo", 16, "var(--text2)")}Undo</button>`}</section>`;
}
function undoLast() {
  const m = lastMod();
  preview([m], false, () => { m.on = false; S.undone = "now"; route(); });
  document.getElementById("sh").textContent = `Undo turning on ${m.name}`;
}
/* Play's moment, over the whole window: the doors swing open and the light comes in. Any key or a click skips it. */
function playMoment() {
  if (S.play_moment === "card" || still()) { playing(); return; }
  sheet.innerHTML = `<div class="moment" role="status">${ink("mark-shield-play-doors-flung-open", 64, "var(--heading)", { at: 176, clip: "arrive" })}<h2>Starting your game</h2><p class="dim">Click or press any key to skip</p></div>`;
  clearTimeout(moment); moment = setTimeout(playing, 2600);
}
function playing() { closeSheet(); showHome("playing"); then("ready", 4000); }
function skipMoment() { if (sheet.querySelector(".moment")) playing(); }
