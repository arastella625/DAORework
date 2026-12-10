/* The window's shell (M1): the header's row, the six tabs, and the banner while a change runs. */
const TABS = { home: "Home", mods: "Mods", fixes: "Fixes", saves: "Saves", history: "History", settings: "Settings" };
const QUILL = '<svg class="quill" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" aria-hidden="true"><path d="M20 3C12 4 7 9 5 17l-1 4M20 3c-1 6-5 10-11 11M20 3l-7 9"/></svg>';
/* after 1.0: the profile's own crest, where the feather is (Art Pass 28's parts) */
const CREST = () => `<span class="arms" title="Your crest, after 1.0">${ink("crest-heater-field", 48, "color-mix(in srgb, var(--accent) 80%, var(--metal))", { at: 40 })}${ink("crest-charge-oak-leaf-stitched", 48, "var(--heading)", { at: 40 })}${ink("crest-heater-rim", 48, "var(--heading)", { at: 40 })}</span>`;

const emblem = (key, size, tint, at = size) => S.look !== "korcari" ? ink(`emblem-${key}`, size, tint, { at })
  : `<svg class="lines" style="width:${at}px;height:${at}px;color:${tint}" viewBox="0 0 32 32" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${EMBLEM_LINES[key]}</svg>`;

function drawShell() {
  const later = S.later === "on";
  document.getElementById("bar").innerHTML = `${later && S.look !== "korcari" ? CREST() : QUILL}<label for="profile">Profile</label>
    ${box(`<select id="profile" class="field" aria-label="Profile">${S.profiles.map((p) => `<option ${p === S.profile ? "selected" : ""}>${clean(p)}</option>`).join("")}<option value="+">New profile…</option></select>`, true)}
    <span class="spacer"></span>
    ${later ? '<button class="btn" type="button" title="Music, after 1.0" aria-label="Music">♪</button>' : ""}
    <button class="btn main play" type="button" data-act="play">Play</button>`;
  document.getElementById("tabs").innerHTML = Object.entries(TABS).map(([key, word]) => {
    return `<a href="#${key}">${emblem(key, 20, "var(--tab)")}${word}<span class="marker" aria-hidden="true"><i class="ink m-tab-gilt-rule-8"></i><i class="ink m-tab-gilt-knot-8"></i><i class="ink m-tab-gilt-rule-8"></i></span></a>`;
  }).join("");
}
function drawBanner() { // over every tab while a change runs: nothing else can be pressed until it's done
  const busy = S.state === "applying", banner = document.getElementById("banner");
  app.toggleAttribute("data-busy", busy); hold();
  if (busy !== banner.hidden) return;
  banner.hidden = !busy;
  banner.innerHTML = busy ? `<b>Turning on 3 mods</b><div class="band" role="progressbar" aria-label="Turning on 3 mods"><span></span></div>
    <span class="dim">Copying the files. You can undo this in History.</span><i class="ink edge m-edge-change-banner-6" aria-hidden="true"></i>` : "";
}

const clean = (words) => words.replace(/[<>&"]/g, "");
function newProfile() {
  openSheet(`<div class="sheet-back"><form class="card sheet" role="dialog" aria-modal="true" aria-labelledby="sh" id="new-profile">${frame("sheet")}
    <h3 id="sh">New profile</h3><p>A profile keeps its own mods, folders and look, so each playthrough can be its own.</p>
    <label class="ask">Name ${box('<input class="field" id="new-name" maxlength="40" autocomplete="off" required>')}</label>
    <div class="acts"><button class="btn main" type="submit">Create</button><button class="btn" type="button" data-act="cancel">Cancel</button></div></form></div>`);
  document.getElementById("new-name").focus();
}
document.addEventListener("submit", (e) => {
  if (e.target.id !== "new-profile") return;
  e.preventDefault();
  const name = clean(document.getElementById("new-name").value).trim();
  if (!name) return;
  if (!S.profiles.includes(name)) S.profiles.push(name);
  S.profile = name; closeSheet(); wear();
  document.getElementById("profile").focus();
});
document.addEventListener("change", (e) => {
  if (e.target.id !== "profile") return;
  if (e.target.value !== "+") { S.profile = e.target.value; wear(); document.getElementById("profile").focus(); return; } // the header's row is drawn again
  e.target.value = S.profile; newProfile();
});
