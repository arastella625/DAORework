/* Where mods overlap (M3). */
function overlapsView() {
  const adders = MODS.filter((m) => m.on && m.adds), files = shared(), quests = questsClash();
  const head = `<div class="about-nav">${back()}</div><div class="about-head"><h2>Where mods overlap</h2></div><div class="status" role="status" data-msg>${S.msg}</div>`;
  if (!quests && adders.length < 2 && !files.length) return `${head}<section class="card">${frame("card")}${place("nothing-overlaps-two-keys-in-two-locks",
    `<p><b>Nothing overlaps</b></p><p class="dim">No two of your mods change the same thing.</p>`)}</section>`;
  const part = (art, title, body, tint = "") => `<section class="card ovl">${frame("card")}<span class="sign">${art}</span><div><h3 ${tint && `style="color:${tint}"`}>${title}</h3>${body}</div></section>`;
  return head + (quests ? part(icon("warning", "var(--warning)", 20), "Could break quests", `<p><b>Party Slots v2</b> and <b>Extra Dog Slot v1.41</b> both change how the party is chosen (<code>party_planner_core.ncs</code>). The game can use only one copy, and it uses Party Slots v2's.</p>
      <p>Keep the one you want, or look on their pages for a patch that joins them.</p>
      <p class="acts">${MODS.filter((m) => m.quests).map((m) => `<button class="btn" type="button" data-act="toggle" data-id="${m.id}">Turn off ${m.name}</button>`).join("")}</p>`, "var(--warning)") : "")
    + (adders.length > 1 ? part(icon("ok", "var(--success)", 20), "Combined, so both work", combined(adders)) : "")
    + (files.length ? part(ink("picture-one-wins-crossed-banners", 24, "var(--text2)"), "Only looks", `<p>${files.length === 1 ? "1 file only changes" : `${files.length} files only change`} how things look. Where two mods ship the same one, the mod later in <a class="back" href="#arrange">Arrange</a> shows.</p>
      <details><summary class="back">Show</summary><table><thead><tr><th>File</th><th>Shared by</th><th>Shows</th></tr></thead><tbody>${files.map((s) => `<tr><td><code>${s.file}</code></td><td>${s.mods.map((m) => m.name).join(", ")}</td><td>${s.mods.at(-1).name}</td></tr>`).join("")}</tbody></table></details>`) : "");
}
function combined(mods) {
  const words = gained(mods).trim();
  return `<p><b>chargenmorphcfg.xml</b>: ${mods.length} mods add to character creation, and DAORework combines their lists so every one of them works. ${words.startsWith("Character") ? `<b>${words}</b>` : ""}</p>
    <details><summary class="back">Which mods</summary><ul>${mods.map((m) => `<li><a class="back" href="#mod-${m.id}">${m.name}</a>: ${m.adds.uncounted ? "adds to character creation" : addsList(m).join(", ")}</li>`).join("")}</ul></details>`;
}
