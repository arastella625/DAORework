/* Where mods overlap (settled in M3). */
function overlapsView() {
  if (!MODS.length) return `${back()}<section class="card">${frame("card")}${place("nothing-overlaps-two-keys-in-two-locks",
    `<p><b>Nothing overlaps</b></p><p class="dim">No two of your mods change the same thing.</p>`)}</section>`;
  const chargen = MODS.filter(m => m.adds && !m.adds.uncounted).concat(MODS.filter(m => m.adds && m.adds.uncounted));
  const sum = k => MODS.filter(m => m.on && m.adds && m.adds[k]).reduce((a, m) => a + m.adds[k], 0);
  return `<a class="back" href="#mods">← Back to your mods</a>
    <div class="about-head"><h2>Where mods overlap</h2></div>${divider()}
    <div class="ovl">
      <section class="card">${frame("card")}${icon("quest", "icon32")}<div><h3 style="color:var(--warning)">Could break quests</h3>
        <p style="margin:0"><b>party_planner_core.ncs</b> · Party Slots v2 and Extra Dog Slot v1.41 both change how the party is chosen. Only one copy can be used, and it's Party Slots v2's.</p>
        <div style="margin-top:10px;display:flex;gap:12px;flex-wrap:wrap"><button class="btn" type="button">Arrange</button><a class="back" href="#mod-party">About Party Slots v2</a></div></div></section>
      <section class="card">${frame("card")}${icon("knot", "icon32")}<div><h3>Combined, so both work</h3>
        <p style="margin:0"><b>chargenmorphcfg.xml</b> · ${chargen.length} mods add to character creation, and DAORework combines their lists so every one of them works.</p>
        <p style="margin:6px 0 0">Character creation has <b>${sum("hairstyles")} more hairstyles</b>, <b>${sum("faces")} faces</b> and <b>${sum("colours")} colours</b>.</p>
        <ul>${chargen.map(m => `<li><a class="back" href="#mod-${m.id}">${m.name}</a> · ${m.adds.uncounted ? "adds to character creation" : Object.entries(m.adds).map(([k, n]) => `${n} ${ADDW[k][1]}`).join(", ")}</li>`).join("")}</ul></div></section>
      <section class="card">${frame("card")}${icon("mirror", "icon32")}<div><h3>Only looks</h3>
        <p style="margin:0">372 files only change how things look. Where two mods ship the same picture, the one later in Arrange shows.</p>
        <details style="margin-top:8px"><summary class="back" style="cursor:pointer">Show</summary><table><thead><tr><th>File</th><th>Shared by</th><th>Shows</th></tr></thead><tbody>
          <tr><td>hf_har_ha5_0d.dds</td><td>Hair Pack, Additional Hairs (Part 1)</td><td>Hair Pack's</td></tr>
          <tr><td>hm_har_hb2_0n.dds</td><td>Hair Pack, Additional Hairs (Part 1)</td><td>Hair Pack's</td></tr>
          <tr><td>uh_eye_0d.dds</td><td>Better Eyes - Silver, Arr-presets</td><td>Better Eyes - Silver's</td></tr>
          <tr><td colspan="3" class="dim">and 369 more</td></tr></tbody></table></details></div></section>
    </div>`;
}

const OTHER = `<section class="card">${frame("card")}<h3>Not part of this mock</h3><p style="margin:0">Fixes, Saves, History and Settings keep their 0.7 layout in 0.8.0. Settings gains <i>Show the guide again</i>.</p></section>`;

/* ---------- render, routing, actions ---------- */
