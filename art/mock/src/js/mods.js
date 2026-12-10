/* Mods (M3): the tiles that filter, and the list as rows or as cards. */
const SORTS = { name: "By name", newest: "Newest first", on: "On first" };
const SHOWS = { all: "All", on: "On", off: "Off", look: "Needs a look" };
const questsClash = () => MODS.filter((m) => m.quests && m.on).length > 1; // two on that change the same script
const clashes = (m) => m.on && m.quests && questsClash();
const needsLook = (m) => !!m.warn || clashes(m);
const ticked = (on = false) => MODS.filter((m) => S.selected.has(m.id) && m.on === on); // those Turn on selected turns on, or Turn off selected off
const warning = (words) => `<span class="warn">${icon("warning", "var(--warning)")}${words}</span>`;
const signs = (m) => (clashes(m) ? warning("Could break quests") : "") + (m.warn ? warning(m.warn) : "");
const dropdown = (key, label, options) => box(`<select class="field" data-list="${key}" aria-label="${label}">${Object.entries(options)
  .map(([v, words]) => `<option value="${v}" ${S[key] === v ? "selected" : ""}>${words}</option>`).join("")}</select>`, true);

function listed() { // the mods the search, the tiles and Show leave, in their order
  const find = S.find.trim().toLowerCase(), byName = (a, b) => a.name.localeCompare(b.name);
  const shown = MODS.filter((m) => (!S.filter || m.kind === S.filter) && m.name.toLowerCase().includes(find)
    && (S.show === "all" || (S.show === "look" ? needsLook(m) : m.on === (S.show === "on"))));
  return S.sort === "newest" ? shown.reverse() : shown.sort(S.sort === "on" ? (a, b) => b.on - a.on || byName(a, b) : byName);
}
const row = (m) => `<div class="mrow" data-act="open" data-id="${m.id}" tabindex="0">
    <label class="ck"><input class="check" type="checkbox" aria-label="Select ${m.name}" data-act="select" data-id="${m.id}" ${S.selected.has(m.id) ? "checked" : ""}>${ink("check-box-gilt", 20, "var(--groove)")}${ink("check-tick-gilt", 20, "var(--heading)").replace('class="', 'class="tick ')}</label>
    ${thumb(m)}<div style="min-width:0"><div class="name">${m.name}</div><div class="sub">${addsText(m)}${signs(m)}</div></div>${sw(m)}</div>`;
const modCard = (m) => `<article class="mcard" data-act="open" data-id="${m.id}" tabindex="0">${frame("card")}${picBox(m, "")}
    <div class="body"><div class="line"><span class="name">${m.name}</span>${sw(m)}</div><div class="sub">${addsText(m)}${signs(m)}</div></div></article>`;
function listBody() {
  const shown = listed();
  return `<div id="list" class="${S.list === "list" ? "list" : "cards"}">${shown.length ? shown.map(S.list === "list" ? row : modCard).join("") : '<p class="dim">No mods match that.</p>'}</div>`;
}
function tile(kind, title) {
  const on = MODS.filter((m) => m.kind === kind && m.on), ok = !on.some(needsLook);
  return `<button class="tile" type="button" aria-pressed="${S.filter === kind}" data-act="filter" data-kind="${kind}">
    ${ink(ok ? "mark-roundel-ready-lantern" : "mark-roundel-needs-a-look-nail", 32, ok ? "var(--success)" : "var(--warning)")}
    <span><b>${title}</b><small>${on.length} on · <span class="${ok ? "ok" : "look"}">${ok ? "Ready" : "Needs a look"}</span></small></span></button>`;
}
function modsView() {
  const move = S.state === "vortex" ? vortexCard() : "", main = move ? "" : "main"; // one main button a page
  if (!MODS.length) return `${move}<div class="status" role="status" data-msg>${S.msg}</div><section class="card">${frame("card")}${place("no-mods-yet-empty-bookcase",
    `<p><b>No mods yet</b></p><p class="dim">Add one, and it waits here until you turn it on. Your game doesn't change until then.</p><button class="btn ${main}" type="button" data-act="add">Add mods</button>`)}</section>`;
  const [picked, pickedOn] = [false, true].map((on) => S.list === "list" ? ticked(on).length : 0), files = shared().length;
  return `${move}<div class="tiles">${tile("addin", "Add-ins")}${tile("override", "Override mods")}${tile("ingame", "Runs in the game")}
      <a class="tile" href="#overlaps">${ink("picture-one-wins-crossed-banners", 24, "var(--text2)", { at: 32 })}<span><b>Where mods overlap</b><small>${questsClash() ? '<span class="look">1 could break quests</span>' : files ? `${files} look${files > 1 ? "s" : ""} shared` : "Nothing to settle"}</small></span></a></div>
    <section class="card">${frame("card")}
      <div class="mods-head"><h3>Your mods</h3>${later() ? setMenu() : ""}</div>
      <div class="toolbar"><button class="btn" type="button" data-act="add">Add mods</button><button class="btn" type="button">Add a folder</button><a class="btn" href="#arrange">Arrange</a>${later() ? button("Try it on", 'data-after data-act="try-on"') : ""}
        ${picked ? `<button class="btn ${main}" type="button" data-act="batch">Turn on ${picked} selected</button>` : ""}${pickedOn ? button(`Turn off ${pickedOn} selected`, 'data-act="batch" data-off="true"') : ""}</div>
      <div class="toolbar">${box(`<input class="field" type="search" id="q" placeholder="Search your mods" aria-label="Search your mods" value="${clean(S.find)}">`, false, "flex:1 1 180px")}
        ${dropdown("show", "Show", SHOWS)}${dropdown("sort", "Sort", SORTS)}
        <div class="seg" role="group" aria-label="Show as"><button type="button" aria-pressed="${S.list === "list"}" data-act="as" data-as="list">List</button><button type="button" aria-pressed="${S.list === "cards"}" data-act="as" data-as="cards">Cards</button></div></div>
      <div class="status" role="status" data-msg>${S.msg}</div>${listBody()}
    </section>`;
}
document.addEventListener("input", (e) => {
  if (e.target.id !== "q") return;
  S.find = e.target.value;
  document.getElementById("list").outerHTML = listBody();
});
document.addEventListener("change", (e) => {
  const key = e.target.dataset.list;
  if (!key) return;
  S[key] = e.target.value;
  route();
});
