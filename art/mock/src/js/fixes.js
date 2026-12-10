/* Fixes (M4): a card for each fix, and what to do when something goes wrong. */
const F = { laa: false, dxvk: false, search: null };
const FIX = { laa: "the 4 GB patch", dxvk: "DXVK" };
const LAA_DOES = ["Changes a copy of the game's program, and keeps the original.", "Lets the game use up to 4 GB of memory."];
const fixSwitch = (key) => `<span class="switched"><span class="dim">${F[key] ? "On" : "Off"}</span>${sw({ id: key, name: FIX[key], on: F[key] }, "fix")}</span>`;
const fixCard = (title, words, state, end) => `<section class="card fix">${frame("card")}<div class="fix-head"><h3>${title}</h3>${state}</div><p>${words}</p>${end}</section>`;
function fixesView() {
  if (F.search) return searchCard();
  const steam = S.game === "steam";
  return `<div class="status" role="status" data-msg>${S.msg}</div><div class="two">
      ${fixCard("4 GB patch", "Lets the game use up to 4 GB of memory, which large texture mods need.",
    steam ? `<span class="locked">${icon("lock")}Can't be used</span>` : fixSwitch("laa"),
    steam ? '<p class="dim">Steam won\'t start the game once it has this patch, so DAORework leaves yours as it is.</p>' : "")}
      ${linux() ? "" : fixCard("DXVK", "Runs the game's graphics in a newer way, which often fixes stutter on today's computers.", F.dxvk ? fixSwitch("dxvk") : "",
    F.dxvk ? "" : '<button class="btn" type="button" data-act="dxvk">Set up DXVK</button>')}</div>
    <h3 class="part">When something goes wrong</h3>
    <div class="two">${fixCard("Find the problem mod", "Turns off half your mods at a time, and you play to see if the problem still happens, until one is left. Everything goes back at the end.", "",
    `<button class="btn main" type="button" data-act="find" ${onCount() ? "" : "disabled"}>Find it</button>`)}${lastGame()}</div>`;
}
const newSince = () => HISTORY.filter((e) => e.kind === "mods" && e.day === "Today" && !e.undone);
function lastGame() { // what's new since a game that went well (ADR-0043)
  const since = newSince().filter((e) => !("search" in e) || e.mods?.length), title = "Since your game last worked";
  if (!since.length) return fixCard(title, "If your game last worked yesterday at 18:10, nothing about your mods has changed since.", "", "");
  return fixCard(title, "If your game last worked yesterday at 18:10, this is what's new since then.", "",
    `<ul>${since.map((e) => `<li>${e.what}</li>`).join("")}</ul><button class="btn" type="button" data-act="go-back">Go back to those mods</button>`);
}
function turnFix(key) { // DXVK's switch only turns it off: it's turned on by setting it up
  const on = !F[key];
  change(`${on ? "Turn on" : "Turn off"} ${FIX[key]}`, [...(on ? LAA_DOES : ["Puts the original files back."]), "You can undo it in History."],
    { then: () => turnedFix(key, on) });
}
function turnedFix(key, on) {
  const did = `${on ? "Turned on" : "Turned off"} ${FIX[key]}`;
  F[key] = on; record(did, { kind: "fixes", fix: key, on }); route(); say(`${did}.`);
}
function setUpDxvk() {
  change("Set up DXVK", ["Nothing changes in your game folder until you apply it.", "You can undo it in History."], {
    then: () => turnedFix("dxvk", true),
    body: `<ol class="steps"><li>Download DXVK from its project's page. <button class="btn" type="button">Open the page ${icon("opens-outside")}</button></li>
      <li data-wait>Choose the file you downloaded. <button class="btn" type="button" data-act="chose">Choose the file</button></li></ol>` });
}

/* Find the problem mod (ADR-0042): half of what could be the cause goes off each round, and the player says what happened. */
const half = (ids) => ids.slice(0, Math.ceil(ids.length / 2));
const modCount = (n) => `${n} mod${n === 1 ? "" : "s"}`;
const tickLine = (id, words, on) => `<label class="tickline"><span class="ck"><input class="check" type="checkbox" id="${id}" ${on ? "checked" : ""}>${ink("check-box-iron", 20, "var(--groove)")}${ink("check-tick-iron", 20, "var(--heading)").replace('class="', 'class="tick ')}</span>${words}</label>`;
function startSearch() {
  if (F.search || !onCount()) { location.hash = "#fixes"; return; } // the one under way, or nothing to look through
  change("Find the problem mod", ["Each round turns off half of the mods that could be the one.", "Nothing is removed, and everything goes back at the end."], { go: "Start",
    body: `<label class="ask">What's going wrong? ${box('<input class="field" id="wrong" placeholder="Such as: the game crashes in Denerim" autocomplete="off">')}</label>
      ${tickLine("keep-looks", "Keep my looks on, and test gameplay mods only")}${tickLine("no-mods", "Check with no mods first, in case it's the game")}`,
    then: (form) => {
      const on = MODS.filter((m) => m.on), gameplay = on.filter((m) => m.kind !== "override");
      const looks = form.querySelector("#keep-looks").checked && gameplay.length > 0; // left out of it, so never ruled out
      const all = (looks ? gameplay : on).map((m) => m.id);
      const none = form.querySelector("#no-mods").checked; // every mod off once, before any halving
      startRound({ round: 1, all, suspects: all, none, off: none ? all : half(all), said: form.querySelector("#wrong").value, gone: false, looks });
      if (location.hash === "#fixes") route(); else location.hash = "#fixes";
    } });
}
function startRound(next) { record(`Round ${next.round} of finding the problem mod`, { search: F.search }); F.search = next; }
function answered(gone) { // the cause is in the half that went off, if the problem went with it
  const s = F.search, left = s.none ? s.all : gone ? s.off : s.suspects.filter((id) => !s.off.includes(id));
  if (s.none && !gone) { s.found = "none"; route(); return; }
  if (s.proof) { s.found = gone ? s.suspects[0] : "none"; route(); return; }
  const next = { ...s, round: s.round + 1, suspects: left, none: false, gone: s.gone || (gone && !s.none) }, one = left.length === 1;
  if (!left.length || (one && next.gone)) { F.search = { ...next, found: left[0] || "none" }; route(); return; }
  next.off = half(left); next.proof = one; // it never went away, so nothing has shown the last one's to blame
  change(`Round ${next.round}: turn off ${modCount(next.off.length)}`, [one ? "One last check, to be sure." : "All your other mods go back on.", "You can undo it in History."],
    { then: () => { startRound(next); route(); } });
}
function endSearch(without) {
  const m = without && MODS.find((x) => x.id === F.search.found);
  change(m ? `Put everything back without ${m.name}` : "Put everything back", ["Turns your mods back on, in the order you had them.", ...(m ? [`${m.name} stays in your Library, off.`] : [])], {
    then: () => {
      record(`Put everything back${m ? ` without ${m.name}` : ""}`, { search: F.search, mods: m ? [m] : [], on: false });
      F.search = null;
      if (m) m.on = false;
      route(); say(m ? `Everything is back, without ${m.name}.` : "Everything is back as it was.");
    } });
}
function foundCard(m) {
  const { looks, none } = F.search;
  return `<section class="card search">${frame("card")}<div class="eyebrow">Find the problem mod</div>
    <div class="found">${m ? thumb(m) : ""}<div><h2>${m ? `It looks like ${m.name}` : `It doesn't look like one of your ${looks ? "gameplay " : ""}mods`}</h2>
    <p>${m ? "The problem went away with it off. Two mods that only clash together can look like this too, so if it comes back, look at what it shares with others."
    : none ? "The problem happened with every mod off, so it's the game itself, or something else on this computer."
    : `The problem happened with each of them off. It could be ${looks ? "one of your looks, " : ""}two mods together, or the game itself.`}</p></div></div>
    <div class="acts">${m ? '<button class="btn main" type="button" data-act="end-without">Put everything back without it</button>' : ""}<button class="btn ${m ? "" : "main"}" type="button" data-act="end">Put everything back</button></div></section>`;
}
const inThe = (n, where) => n === 1 ? `It's the one ${where}` : `It's one of the ${n} ${where}`;
const SAYS = { on: "still on", off: "off this round", cleared: "ruled out" };
function searchCard() {
  const s = F.search;
  if (s.found) return foundCard(MODS.find((m) => m.id === s.found));
  const last = s.suspects.length === 1;
  const is = (id) => s.off.includes(id) ? "off" : s.suspects.includes(id) ? "on" : "cleared";
  const suspect = (m) => `<span class="suspect" data-is="${is(m.id)}" title="${m.name}, ${SAYS[is(m.id)]}">${thumb(m)}${is(m.id) === "cleared" ? icon("ok", "var(--success)", 20) : ""}<span class="sr">${m.name}: ${SAYS[is(m.id)]}</span></span>`;
  const answer = (act, words, means) => `<button class="btn" type="button" data-act="${act}"><b>${words}</b><span class="dim">${means}</span></button>`;
  return `<section class="card search">${frame("card")}<div class="eyebrow">Find the problem mod</div>
    <h2>Round ${s.round}: ${s.none ? "no mods at all" : s.proof ? "one last check" : `${modCount(s.suspects.length)} could be the one`}</h2>
    ${s.said ? `<p class="dim">You said the problem is: ${clean(s.said)}</p>` : ""}
    <div class="suspects">${s.all.map((id) => suspect(MODS.find((m) => m.id === id))).join("")}</div>
    <ul class="key">${Object.entries(SAYS).map(([k, words]) => `<li data-is="${k}">${s.all.filter((id) => is(id) === k).length} ${words}</li>`).join("")}</ul>
    <p class="warn">${icon("warning", "var(--warning)")}Don't save while testing. A save made with mods off can break for good.</p>
    <p>Press <b>Play</b>, then come back and say what happened.</p>
    <div class="answers">${answer("still", "Yes, still happening", s.none ? "So it isn't your mods" : last ? "So it isn't this mod" : inThe(s.suspects.length - s.off.length, "still on"))}${answer("gone", "No, it's gone", s.none ? "So it's one of your mods" : last ? "So it's this mod" : inThe(s.off.length, "turned off"))}</div>
    <button class="btn quiet" type="button" data-act="end">Stop, and turn everything back on</button></section>`;
}
const FIX_ACTS = {
  fix: (t) => turnFix(t.dataset.id), dxvk: setUpDxvk, find: startSearch,
  still: () => answered(false), gone: () => answered(true), end: () => endSearch(false), "end-without": () => endSearch(true),
  chose: (t) => {
    const li = t.closest("li");
    li.innerHTML = "<b>dxvk-2.4.tar.gz</b> is ready."; delete li.dataset.wait; waitForPicks();
    sheet.querySelector("[data-act=apply]").focus();
  },
  "go-back": () => undoTo(HISTORY.indexOf(newSince().at(-1)), "Go back to those mods"),
};
