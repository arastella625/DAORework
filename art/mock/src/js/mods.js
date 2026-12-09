/* Mods (settled in M3). */
function modsView() {
  const by = k => MODS.filter(m => m.kind === k), on = k => by(k).filter(m => m.on).length;
  const tile = (k, title, ok) => `<button class="tile" type="button" aria-pressed="${S.filter === k}" data-act="filter" data-kind="${k}">
      ${ink(ok ? "mark-roundel-ready-lantern" : "mark-roundel-needs-a-look-nail", 32, ok ? "var(--success)" : "var(--warning)")}
      <span><b>${title}</b><small>${on(k)} on · <span class="${ok ? "ok" : "look"}">${ok ? "Ready" : "Needs a look"}</span></small></span></button>`;
  const shown = MODS.filter(m => !S.filter || m.kind === S.filter);
  const rows = shown.map(m => `<div class="mrow" data-act="open" data-id="${m.id}">
      <label class="ck"><input class="check" type="checkbox" aria-label="Select ${m.name}" data-act="select" data-id="${m.id}" ${S.selected.has(m.id) ? "checked" : ""}>${ink("check-box-gilt", 20, "var(--groove)")}${ink("check-tick-gilt", 20, "var(--heading)").replace('class="', 'class="tick ')}</label>
      ${thumb(m)}
      <div style="min-width:0"><div class="name">${m.name}</div><div class="sub">${addsText(m)}${m.quests ? `<span class="warn">${icon("warn")}Could break quests</span>` : ""}${m.warn ? `<span class="warn">${icon("warn")}${m.warn}</span>` : ""}</div></div>
      ${sw(m)}</div>`).join("");
  const cards = shown.map(m => `<article class="mcard" data-act="open" data-id="${m.id}">${frame("card")}${picBox(m, "")}
      <div class="body"><div class="line"><span class="name">${m.name}</span>${sw(m)}</div>
      <div class="sub dim" style="font-size:13px;display:flex;flex-wrap:wrap;gap:4px 10px">${addsText(m)}${m.quests ? `<span class="warn">${icon("warn")}Could break quests</span>` : ""}</div></div></article>`).join("");
  if (!MODS.length) return `<section class="card">${frame("card")}${place("no-mods-yet-empty-bookcase",
    `<p><b>No mods yet</b></p><p class="dim">Add one, and it waits here until you turn it on. Your game doesn't change until then.</p><button class="btn main" type="button">Add mods</button>`)}</section>`;
  const sel = S.selected.size;
  return `<div class="tiles">
      ${tile("addin", "Add-ins", true)}${tile("override", "Override mods", true)}${tile("ingame", "Runs in the game", false)}
      <a class="tile" href="#overlaps" style="text-decoration:none;color:inherit">${icon("knot", "icon32")}<span><b>Where mods overlap</b><small>2 could break quests · 1 combined</small></span></a></div>
    <section class="card">${frame("card")}<h3>Your mods</h3>
      <div class="toolbar"><button class="btn" type="button">Add mods</button><button class="btn" type="button">Add a folder</button>
        ${box('<input class="field" type="search" id="q" placeholder="Search your mods" aria-label="Search your mods">', false, "flex:1 1 160px")}
        <div class="seg" role="group" aria-label="Show as"><button type="button" aria-pressed="${S.list === "list"}" data-act="as" data-as="list">List</button><button type="button" aria-pressed="${S.list === "cards"}" data-act="as" data-as="cards">Cards</button></div>
        ${S.list === "list" && sel ? `<button class="btn main" type="button" data-act="batch">Turn on ${sel} selected</button>` : ""}</div>
      <div class="status" role="status" id="msg">${S.msg}</div>
      ${S.list === "list" ? `<div class="list">${rows}</div>` : `<div class="cards">${cards}</div>`}
    </section>`;
}
