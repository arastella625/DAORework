/* About this mod (settled in M3). */
function aboutView(m) {
  const i = S.lead[m.id] || 0;
  const lead = m.pics.length ? picBox(m, "lead", i) : `<div class="pic lead">${crest(m, 96)}</div>`;
  const thumbs = m.pics.length > 1 ? `<div class="thumbs">${m.pics.map((p, j) => `<button type="button" aria-pressed="${i === j}" aria-label="Picture ${j + 1}" data-act="lead" data-id="${m.id}" data-i="${j}"><img src="${picture(...p)}" alt=""></button>`).join("")}</div>` : "";
  const shares = { "hairs-1": "Hair Pack (both change 3 textures; Hair Pack's copy shows)", "party": "Extra Dog Slot v1.41 (party_planner_core.ncs; Party Slots v2's copy is used)", "dog": "Party Slots v2 (party_planner_core.ncs; Party Slots v2's copy is used)" }[m.id] || "No other mod";
  return `<a class="back" href="#mods">← Back to your mods</a>
    <div class="about-head"><h2>${m.name}</h2><span style="display:flex;gap:10px;align-items:center"><span class="dim">${m.on ? "On" : "Off"}</span>${sw(m)}</span></div>
    ${divider()}
    <div class="about">
      <div><div>${lead}</div>${thumbs}
        <div style="margin-top:10px"><button class="btn quiet" type="button">Add a picture</button></div></div>
      <div class="facts">
        ${m.desc ? `<p class="desc">${m.desc}</p>` : `<p class="dim" style="margin:0">This mod came without a description.</p>`}
        ${m.author ? `<div class="dim">By ${m.author}</div>` : ""}
        ${m.adds ? `<div><div class="eyebrow" style="margin-bottom:6px">What it adds</div><div class="chips">${m.adds.uncounted ? `<span class="chip">${icon("mirror")}Adds to character creation</span>` : Object.entries(m.adds).map(([k, n]) => `<span class="chip">${icon(ADDW[k][0])}${n} ${ADDW[k][1]}</span>`).join("")}</div></div>` : ""}
        ${(m.quests || m.warn) ? `<div class="chips">${m.quests ? `<span class="chip warnc">${icon("warn")}Could break quests</span>` : ""}${m.warn ? `<span class="chip warnc">${icon("warn")}${m.warn}</span>` : ""}</div>` : ""}
        <div><a class="back" href="#mods" data-act="nolink">Open the mod's page</a> <span class="dim" style="font-size:12px">(opens your browser)</span></div>
        <details class="det"><summary>Details</summary><dl class="kv">
          <dt>Kind</dt><dd>${KIND[m.kind]}</dd><dt>Files</dt><dd>${m.files}</dd><dt>From</dt><dd>${m.from}</dd>
          <dt>Antivirus</dt><dd>No threats found (Microsoft Defender)</dd><dt>Shares files with</dt><dd>${shares}</dd>
          ${m.kind === "addin" ? `<dt>Priority</dt><dd>${m.id === "party" ? "109 · wins" : "100 · loses"}</dd>` : ""}</dl></details>
      </div></div>`;
}
