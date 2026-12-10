/* About this mod (M3): a sheet down the window's right, the list still beside it. */
function aboutMod(m) {
  const i = S.lead[m.id] || 0;
  const lead = m.pics.length ? picBox(m, "lead", i) : `<div class="pic lead">${crest(m, 96)}</div>`;
  const thumbs = m.pics.length > 1 ? `<div class="thumbs">${m.pics.map((p, j) => `<button type="button" aria-pressed="${i === j}" aria-label="Picture ${j + 1}" data-act="lead" data-id="${m.id}" data-i="${j}"><img src="${picture(...p)}" alt=""></button>`).join("")}</div>` : "";
  return `<div class="about-head"><h2 id="sh">${m.name}</h2><span class="switched"><span class="dim">${m.on ? "On" : "Off"}</span>${sw(m)}</span></div>
    <div class="status" role="status" data-msg>${S.msg}</div>
    <div class="about"><div>${lead}${thumbs}<button class="btn quiet" type="button">Add a picture</button></div>
      <div class="facts">${needsLook(m) ? `<div class="signs">${signs(m)}</div>` : ""}
        ${m.desc ? `<p class="desc">${m.desc}</p>` : '<p class="dim">This mod came without a description.</p>'}
        ${m.author ? `<div class="dim">By ${m.author}</div>` : ""}${adds(m)}${options(m)}
        <div><a class="back" href="#mods" data-act="nolink">Open the mod's page ${icon("opens-outside", "var(--accent-text)")}</a></div>
        ${details(m)}</div></div>`;
}
function adds(m) {
  if (!m.adds) return "";
  const words = m.adds.uncounted ? "Adds to character creation" : addsList(m).join(" and ");
  const rows = !m.adds.uncounted ? `<details class="adds-all"><summary>See what it adds</summary><table>${addsFor(m)
    .map(([what, who, n, names]) => `<tr><th>${who}</th><td>${n} ${what}<br><span class="dim">${names}</span></td></tr>`).join("")}</table></details>` : "";
  return `<div><div class="eyebrow">What it adds</div><p>${words}</p>${rows}${later() && rows ? button("Try it on", `data-after data-act="try-on" data-id="${m.id}"`) : ""}</div>`;
}
function options(m) {
  if (!m.options) return "";
  const picks = Object.keys(m.options).map((choice) => m.pick[choice] ? `${choice}: <b>${m.pick[choice]}</b>` : `${choice}: ${m.options[choice].join(" or ")}`);
  return `<div><div class="eyebrow">Options</div><p>${picks.join("<br>")}</p>${m.on ? `<button class="btn" type="button" data-act="options" data-id="${m.id}">Change options</button>`
    : '<p class="dim">Turning it on asks which you want.</p>'}</div>`;
}
function details(m) {
  const share = shared().filter((s) => s.mods.includes(m)), wins = share.filter((s) => s.mods.at(-1) === m).length;
  const others = [...new Set(share.flatMap((s) => s.mods).filter((x) => x !== m).map((x) => x.name))];
  const words = others.length ? `${others.join(", ")}. ${wins === share.length ? "This mod's copy is used." : wins ? `This mod's copy is used for ${wins} of ${share.length}.` : "Another mod's copy is used."}` : clashes(m) ? "Another add-in. Party Slots v2's copy is used." : "No other mod";
  return `<details class="det"><summary>Details</summary><dl class="kv"><dt>Kind</dt><dd>${KIND[m.kind]}</dd><dt>Files</dt><dd>${m.files}</dd><dt>From</dt><dd>${m.from}</dd>
    <dt>Antivirus</dt><dd>${linux() ? "Not scanned" : "No threats found (Microsoft Defender)"}</dd><dt>Shares files with</dt><dd>${words}</dd>
    ${m.kind === "addin" ? `<dt>Priority</dt><dd>${clashes(m) ? (/Party/.test(m.name) ? "109 · wins" : "100 · loses") : "100"}</dd>` : ""}</dl>${later() ? button("Look inside", `data-after data-act="inside" data-id="${m.id}"`) : ""}</details>`;
}
function neighbours(m) { // the mods either side of it in the list, to look through them all
  const all = listed(), at = all.indexOf(m);
  const to = (x, words) => x ? `<a class="back" href="#mod-${x.id}">${words}</a>` : "";
  return at < 0 ? "" : `<span class="beside">${to(all[at - 1], "‹ Previous")}${to(all[at + 1], "Next ›")}</span>`;
}
let kept; // how a mod's sheet was left, so it's the same drawn again, or once a preview over it closes
function keep() {
  const within = sheet.querySelector(".within"), at = document.activeElement;
  if (within) kept = { hash: location.hash, top: within.scrollTop, open: [...within.querySelectorAll("details")].map((d) => d.open),
    focus: sheet.contains(at) ? sameAs(at) : at === document.body ? "" : null }; // null: it's in the switches above the window
}
function aboutSheet(m) {
  keep();
  const was = kept?.hash === location.hash && kept, moved = was || S.beside || still(); // looking through them, it doesn't slide in again
  openSheet(`<div class="sheet-back side"><div class="card sheet drawer" ${moved ? "" : 'data-new=""'} role="dialog" aria-modal="true" aria-labelledby="sh">${frame("sheet")}
    <div class="about-nav">${neighbours(m)}<button class="btn" type="button" data-act="cancel" aria-label="Close">${icon("close")}</button></div>
    <div class="within">${aboutMod(m)}</div></div></div>`);
  kept = null;
  const top = Math.max(0, -app.getBoundingClientRect().top) / (S.scale / 100);
  sheet.querySelector(".drawer").style.cssText = `margin-top:${top}px;height:${Math.min(innerHeight / (S.scale / 100), app.clientHeight - top)}px`;
  if (was) {
    const within = sheet.querySelector(".within");
    within.querySelectorAll("details").forEach((d, i) => { d.open = was.open[i]; });
    within.scrollTop = was.top;
    if (was.focus === null) return;
  }
  ((was.focus && sheet.querySelector(was.focus)) || sheet.querySelector("[data-act=cancel]")).focus({ preventScroll: true });
}
