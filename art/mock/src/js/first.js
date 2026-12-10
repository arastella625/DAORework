/* The first run (M8): the open door, the Hall whose lanterns light as each check passes, and the compass if there's no
   game. The guide (guide.js) follows. */
const FIRST = ["welcome", "hall", "nogame"]; // until there's a game, nothing can be played
function welcomeCard(fresh) {
  return `<section class="card hero first">${frame("card")}${ink("mark-shield-welcome-open-door", 64, "var(--heading)", { clip: fresh ? "arrive" : "", at: 128 })}
    <div><h2>Welcome</h2><p>DAORework looks after your Dragon Age: Origins mods. First, it needs to find your game.</p>
    <button class="btn main" type="button" data-act="hero">Find your game</button></div>
    <div class="choose"><p class="dim">Pick a look to start with. Settings has more.</p><div class="tiles">${Object.keys(LOOK_SAYS).map(lookTile).join("")}</div></div></section>`;
}
const HALL = ["unlit", "one-lit", "two-lit", "three-lit"];
const CHECKS = ["Your game", "Your saves and mods", "Room for backups"];
let lighting;
function lightHall() { // one after another, as each check passes
  clearTimeout(lighting);
  if (S.hall < 3) lighting = setTimeout(() => { if (S.state !== "hall") return; S.hall++; if ((location.hash || "#home") === "#home") route(); lightHall(); }, 1700);
}
function hallCard(fresh) {
  const done = S.hall === 3;
  return `<section class="card hero first" data-state="hall">${frame("card")}${ink(`mark-hall-${HALL[S.hall]}`, 80, "var(--heading)", { clip: fresh && "arrive", at: 120 })}
    <div role="status"><h2>${done ? "All set" : "Finding your game"}</h2><p>${done ? "Everything DAORework needs is here." : "It looks on every drive, so this can take a moment."}</p>
    <ul class="checks">${CHECKS.map((c, i) => `<li data-done="${i < S.hall}">${i < S.hall ? icon("ok", "var(--success)", 20) : ""}${c}</li>`).join("")}</ul></div>
    <button class="btn main" type="button" data-act="hall" ${done ? "" : 'style="visibility:hidden"'}>Start the guide</button></section>`;
}
function noGameCard() {
  return `<section class="card hero first">${frame("card")}${ink("place-no-game-found-yet-compass-on-a-map", 120, "var(--heading)", { at: 168 })}
    <div><h2>No game found yet</h2><p>Show DAORework where Dragon Age: Origins is, and it will remember.</p>
    <p class="dim">From Steam? Right-click the game there, then <b>Manage</b> and <b>Browse local files</b>: that's the folder.</p>
    <div class="guide-actions"><button class="btn main" type="button" data-act="found">Choose the folder</button><button class="btn" type="button" data-act="found">Look again</button></div></div></section>`;
}
const FIRST_ACTS = {
  found: () => showHome("hall"),
  hall: () => { showHome("guide"); G.picked = "found"; G.step = 1; guideShow(); }, // the Hall found the game, so that step's done
};
