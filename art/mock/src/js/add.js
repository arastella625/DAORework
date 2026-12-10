/* Mods on their way in (M10): added from a download, taken over from the game, or moved from Vortex. */
const NEW = [{ id: "new-cloaks", name: "Warm Cloaks", file: "Warm Cloaks.zip" },
  { id: "new-hair", name: "Hair Pack 1.3", file: "Hair Pack 1.3.7z", over: "Hair Pack" },
  { id: "new-camp", name: "A Bigger Camp", file: "A Bigger Camp.dazip", found: true }];
const added = new Set(), waiting = () => NEW.filter((n) => !added.has(n.id)), older = (n) => MODS.find((m) => m.name === n.over);
const whatItIs = (n) => older(n) ? `Newer than the ${n.over} you have` : n.found ? "Already in your game. Adding it takes that copy over, so there's no second one." : "New";
function addMods() {
  const row = (n) => tickLine(n.id, `<span class="grow"><b>${n.name}</b><br><span class="dim">${whatItIs(n)}</span></span>${older(n) ? box(`<select class="field" data-for-new="${n.id}" aria-label="Which ${n.over}"><option value="this">Use this one instead</option><option value="">Keep both</option></select>`, true) : ""}`, true);
  change("Add mods", waiting().length ? ["They wait in your list, off, until you turn them on.", linux() ? "Nothing scans them for viruses on Linux." : "Your antivirus checks each one first."] : [], { go: "Add them",
    body: `${waiting().length ? `<p class="dim">In your Downloads folder:</p>${waiting().map(row).join("")}` : '<p data-wait class="dim">Nothing new in your Downloads folder.</p>'}
      <p class="dim">Or drop files anywhere on this window. ${button("Choose a file")}</p>`, then: addThem });
}
function addThem(form) {
  const chosen = waiting().filter((n) => form.querySelector(`#${n.id}`).checked);
  for (const n of chosen) {
    added.add(n.id);
    if (form.querySelector(`[data-for-new="${n.id}"]`)?.value) continue; // in place of the one that's there
    const m = { id: n.id, name: n.name, kind: n.file.endsWith("dazip") ? "addin" : "override", on: !!n.found, adds: null, pics: [], desc: "", author: "", from: n.file, files: "12 files, 8 MB" };
    MODS.push(m);
    if (n.found) record(`Took over ${n.name}`, { mods: [m], on: true });
  }
  if (!chosen.length) return;
  if (location.hash === "#mods") route(); else location.hash = "#mods";
  say(`Added ${modCount(chosen.length)}. What's new is off until you turn it on.`);
}

/* Mods put in the game by hand, taken over in one change (ADR-0015). */
const HAND = ["Bright Eyes", "Old Forest", "Quiet Nights"];
function takeOver() {
  ask("Take over 4 mods", ["They join your other mods, so you can turn them off or undo them.", "Your game plays as it does now.", "You can undo it in History."], { go: "Take them over",
    body: `${HAND.map((name, i) => tickLine(`hand${i}`, name, true)).join("")}${tickLine("hand3", `<span class="grow">6 loose files, called ${box('<input class="field" aria-label="A name for them" value="Loose files" maxlength="30">')}</span>`, true)}
      <div class="wins"><span class="grow" id="wins">${wins("Bright Eyes", "Better Eyes")}</span>${button("Swap", 'data-act="swap"')}</div>`,
    then: (form) => { const n = form.querySelectorAll(".check:checked").length; if (!n) return; record(`Took over ${modCount(n)} that ${n === 1 ? "was" : "were"} already in your game`, { state: "first" }); showHome("checking"); then("ready", 2200); } });
}
const wins = (first, second) => `<b>${first} shows</b><span class="dim">It and ${second} change the same eyes, and the game can use only one.</span>`;

/* A change that stopped part way (a crash, a power cut): nothing else can change until it's settled. */
const stopped = () => HISTORY.find((e) => !e.undone);
function settle(finish) {
  ask(finish ? "Finish it" : "Put it back", [finish ? "Copies the files it hadn't got to." : "Puts every file back as it was before.", "Then everything can change again."], { go: finish ? "Finish it" : "Put it back",
    then: () => {
      if (!finish && stopped()) undo(stopped());
      showHome(finish ? "applied" : S.state === "unfinished" ? "ready" : S.state); // or what undoing it says
      view.querySelector(".hero .btn")?.focus({ preventScroll: true });
    } });
}

/* Moving from Vortex (ADR-0028 section 3): three steps, the middle one in Vortex itself. */
const V = { step: 0 };
const MOVES = [["Copy them", "DAORework makes its own copy of each mod. Your game doesn't change.", "Copy 5 mods"],
  ["Purge in Vortex", "In Vortex, choose Dragon Age: Origins and press Purge on its Mods page. Then stop managing the game there.", "Check again"],
  ["Turn them on", "Vortex's files are gone, and your copies are ready.", "Turn them on…"]];
function vortexCard() {
  return card("Move from Vortex", `<p class="dim">Vortex is looking after 5 mods in your game. Three steps, and they're yours here.</p>${MOVES.map(([title, words, go], i) =>
    `<div class="move" data-is="${i < V.step ? "done" : i === V.step ? "now" : "next"}">${line(i < V.step ? icon("ok", "var(--success)", 20) : `<span class="num">${i + 1}</span>`, title, words,
      i === V.step ? `<button class="btn main" type="button" data-act="vortex">${go}</button>` : "")}</div>`).join("")}`);
}
function moveOn() {
  if (V.step < 2) {
    V.step++; route(); say(V.step === 1 ? "Copied 5 mods. Your game hasn't changed." : "Vortex's files are gone.");
    view.querySelector("[data-act=vortex]").focus({ preventScroll: true });
    return;
  }
  ask("Turn on 5 mods", ["Puts your copies into your game, in the order Vortex had them.", "You can undo it in History."], {
    then: () => { record("Moved 5 mods from Vortex", { state: "vortex" }); choose("state", "ready"); route(); say("Moved 5 mods from Vortex."); } });
}
const ADD_ACTS = {
  add: addMods, vortex: moveOn, "put-back": () => settle(false),
  swap: () => { const w = sheet.querySelector("#wins"), hand = w.firstChild.textContent.startsWith("Bright"); w.innerHTML = hand ? wins("Better Eyes", "Bright Eyes") : wins("Bright Eyes", "Better Eyes"); },
};
