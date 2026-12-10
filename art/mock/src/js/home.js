/* Home (settled in M2). Each headline: its mark, the mark's colour, the words, and its button. */
const HEAD = {
  first: ["one-thing-first-signpost", "var(--accent-text)", "One thing first", "4 mods are already in your game. Take them over, and you can turn them off or undo them like any other.", "Take them over…"],
  vortex: ["one-thing-first-signpost", "var(--accent-text)", "One thing first", "Vortex is looking after 5 mods in your game. Move them here, so only one program changes it.", "Move them here"],
  unfinished: ["needs-a-look-nail", "var(--warning)", "A change stopped", "Finish it or put it back, and you can carry on.", "Finish it…"],
  notready: ["needs-a-look-nail", "var(--warning)", "Not ready yet", "Upscaler Overlay needs DAO Lib to run inside the game, and DAO Lib is off.", "Turn on DAO Lib"],
  ready: ["ready-lantern", "var(--success)", "Ready to play", "", "See your mods"],
  without: ["without-your-mods-candle", "var(--text2)", "Ready to play, without your mods", "Your mods are all off, so the game starts as it came.", "Turn mods on"],
  applying: ["applying-doors-shut", "var(--heading)", "Making your changes", "The doors are shut while your mods go in.", null],
  applied: ["applied-barred-door", "var(--success)", "Done", "Your mods are in. You can undo this in History.", "See your mods"],
  playing: ["play-doors-flung-open", "var(--heading)", "Starting your game", "Have a good time in Ferelden.", null],
};
const FLAMES = ["ready", "without"]; // the two that burn on, once their clip has played (ADR-0057 section 2)
function headlineCard(fresh) {
  const [mark, tint, h, p, b] = HEAD[S.state], flame = FLAMES.includes(S.state) ? "idle" : "";
  const words = S.state === "unfinished" ? `${stopped()?.what || "Your last change"} stopped part way. ${p}` : S.state !== "ready" ? p : MODS.length ? `${onCount()} mods are on, and the game was checked a moment ago. Nothing needs you. Enjoy the game.`
    : "Your game is ready as it came. Add your first mod whenever you like.";
  return `<section class="card hero" data-state="${S.state}" aria-live="polite">${frame("card")}
    <div class="seat">${ink(`mark-shield-${mark}`, 64, tint, { clip: fresh ? "arrive" : flame, then: flame, at: 96 })}</div>
    <div><h2>${h}</h2><p>${words}</p>${b ? `<button class="btn main" type="button" data-act="hero">${b}</button>` : ""}${S.state === "unfinished" ? button("Put it back…", 'data-act="put-back"') : ""}</div></section>`;
}
function heroCard(fresh) {
  if (S.state === "guide") return guideCard();
  if (S.state === "welcome") return welcomeCard(fresh);
  if (S.state === "hall") return hallCard(fresh);
  if (S.state === "nogame") return noGameCard();
  if (S.state === "checking") return `<section class="card hero" data-state="checking">${frame("card")}<div class="seat">${emblem("history", 32, "var(--heading)", 52)}</div>
    <div><h2>Checking your game</h2><p>This takes a moment on a large install. You can carry on meanwhile.</p><div class="band" role="progressbar" aria-label="Checking your game"><span></span></div></div></section>`;
  return headlineCard(fresh);
}
function homeView() {
  const key = `${S.state}${S.state === "hall" ? S.hall : ""}`, fresh = S.shown !== key; // a clip plays when the headline changes, not each time Home shows
  S.shown = key;
  if (["hall", "nogame", "guide", "welcome"].includes(S.state)) return heroCard(fresh);
  const look = [
    ...(waiting().length ? [["folder", "--text2", `${waiting().length} new download${waiting().length > 1 ? "s" : ""}`, "Mods in your Downloads folder that aren't added yet.", "Add them…", "add"]] : []),
    ...(S.state !== "notready" ? [] : [["search", "--text2", "Find the problem mod", "If the game crashes, this finds the mod behind it in a few tries.", "Find it", "find"]]),
    ...(F.laa || S.game === "steam" ? [] : [["info", "--accent-text", "Turn on the 4 GB patch", "The game can use only 2 GB of memory, which large mods and texture packs run out of.", "Preview", "fix"]]),
  ];
  const lines = nexusRow() + look.map(([pic, tint, b, p, a, act]) => `<div class="row">${icon(pic, `var(${tint})`, 20)}<div class="grow"><b>${b}</b><span class="dim">${p}</span></div><button class="btn" type="button" ${act ? `data-act="${act}" data-id="laa"` : ""}>${a}</button></div>`).join("");
  return `<div class="${HISTORY.length ? "home-top" : ""}">${heroCard(fresh)}${HISTORY.length ? lastCard() : ""}</div>${lines && card("Worth a look", lines)}`;
}
/* The last change, and its undo: the bar lifts off the doors once it's undone. */
function lastCard() {
  const e = HISTORY[0], m = e.mods?.length === 1 && e.mods[0];
  return `<section class="card last" aria-label="Last change">${frame("card")}<div class="eyebrow">Last change</div>
    <div class="what">${e.undone ? ink("mark-shield-applying-doors-shut", 64, "var(--text2)", { at: 46, clip: S.lift === "doors" ? "undo" : "" }) : m ? thumb(m) : ink("mark-shield-applied-barred-door", 64, "var(--text2)", { at: 46 })}
    <p><b>${e.undone ? "Undone: " : ""}${e.what}</b><br><span class="dim">${e.time === "Just now" ? "Just now" : `${e.day}, ${e.time}`}</span></p></div>
    ${e.undone ? '<a class="btn" href="#history">See History</a>' : `<button class="btn" type="button" data-act="undo-last">${icon("undo")}Undo</button>`}</section>`;
}
/* Play's moment, over the whole window: the doors swing open and the light comes in. Any key or a click skips it. */
function playMoment() {
  if (still()) { playing(); return; }
  openSheet(`<div class="moment" role="status">${ink("mark-shield-play-doors-flung-open", 64, "var(--heading)", { at: 176, clip: "arrive" })}<h2>Starting your game</h2><p class="dim">Click or press any key to skip</p></div>`);
  clearTimeout(moment); moment = setTimeout(playing, 2600);
}
const WAITS = ["first", "vortex", "unfinished", "notready"]; // what a game doesn't settle
function playing() { const after = WAITS.includes(S.state) ? S.state : "ready"; showHome("playing"); then(after, 4000); }
function skipMoment() { if (sheet.querySelector(".moment")) playing(); }
