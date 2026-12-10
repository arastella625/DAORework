// the whole-window check: contrast, names, sizes, order and spill, over every look and page
window.audit = async function () {
  const cv = document.createElement("canvas").getContext("2d", { willReadFrequently: true });
  const rgba = (c) => { cv.clearRect(0, 0, 1, 1); cv.fillStyle = "#000"; cv.fillStyle = c; cv.fillRect(0, 0, 1, 1); const d = cv.getImageData(0, 0, 1, 1).data; return [d[0], d[1], d[2], d[3] / 255]; };
  const over = (t, b) => t.slice(0, 3).map((v, i) => v * t[3] + b[i] * (1 - t[3]));
  const lum = (c) => { const f = c.map((v) => (v /= 255) <= .03928 ? v / 12.92 : ((v + .055) / 1.055) ** 2.4); return .2126 * f[0] + .7152 * f[1] + .0722 * f[2]; };
  const ratio = (a, b) => { const [x, y] = [lum(a), lum(b)].sort((m, n) => n - m); return (x + .05) / (y + .05); };
  const bgOf = (el) => { const stack = []; for (let e = el; e; e = e.parentElement) { const c = rgba(getComputedStyle(e).backgroundColor); if (c[3]) { stack.push(c); if (c[3] > .99) break; } } return stack.reverse().reduce((b, c) => over(c, b), [11, 8, 16]); };
  const alpha = (el) => { let a = 1; for (let e = el; e; e = e.parentElement) a *= +getComputedStyle(e).opacity; return a; };
  const bad = { contrast: {}, name: {}, size: {}, order: {}, spill: {} };
  const note = (kind, key, where) => { (bad[kind][key] ||= new Set()).add(where); };
  const check = (root, where) => {
    const w = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
    for (let n; (n = w.nextNode());) {
      const el = n.parentElement, cs = getComputedStyle(el); if (!n.data.trim() || !el.offsetParent || cs.visibility === "hidden" || el.closest(".sr, option, [inert] *, :disabled, [data-undone], style, script")) continue;
      if (el.closest("[data-msg]")) continue;
      const b = bgOf(el), t = rgba(cs.color); t[3] *= alpha(el); const r = ratio(over(t, b), b), big = parseFloat(cs.fontSize) >= 24 || (parseFloat(cs.fontSize) >= 18.6 && +cs.fontWeight >= 700);
      (window.low ||= []).push([+r.toFixed(2), S.look, n.data.trim().slice(0, 20)]); if (r < (big ? 3 : 4.5)) note("contrast", `${el.tagName}.${el.className} "${n.data.trim().slice(0, 24)}" ${r.toFixed(2)}`, where);
    }
    let last;
    for (const el of root.querySelectorAll("a[href], button, input, select, [tabindex]")) {
      if (!el.offsetParent || el.disabled) continue;
      const name = el.getAttribute("aria-label") || el.textContent.trim() || el.title || el.labels?.[0]?.textContent.trim() || (el.getAttribute("aria-labelledby") && "x");
      if (!name) note("name", el.outerHTML.slice(0, 90), where);
      const r = (el).getBoundingClientRect();
      if ((r.height < 23 || r.width < 23) && !["summary"].includes(el.localName) && !el.closest("p, li, .sub, .status") && !el.matches("input[type=radio]")) note("size", `${el.className || el.localName} "${name.slice(0, 20)}" ${Math.round(r.width)}x${Math.round(r.height)}`, where);
      if (last && r.bottom < last.top - 4 && r.left <= last.left + 4) note("order", `${name.slice(0, 24)} after ${last.name}`, where);
      last = { top: r.top, left: r.left, name: name.slice(0, 24) };
      if (r.right > app.getBoundingClientRect().right + 1) note("spill", name.slice(0, 30), where);
    }
  };
  const looks = ["witch", "blood", "fade", "korcari"];
  for (const look of looks) {
    set("look", look);
    for (const lib of ["some", "none"]) for (const st of Object.keys(CHOICES.state)) {
      S.library = lib; MODS = LIBRARIES[lib]; HISTORY = past(); S.state = st;
      view.innerHTML = homeView(); check(app, `${look}/home-${st}-${lib}`);
    }
    for (const lib of ["some", "real", "none"]) { S.library = lib; MODS = LIBRARIES[lib]; HISTORY = past(); S.state = "ready";
      for (const list of ["list", "cards"]) { S.list = list; for (const v of ["mods", "overlaps", "arrange", "fixes", "saves", "history"]) { view.innerHTML = VIEWS[v](); check(view, `${look}/${v}-${lib}`); } }
      for (const p of Object.keys(PARTS)) { S.part = p; view.innerHTML = settingsView(); check(view, `${look}/settings-${p}`); } }
    S.library = "some"; MODS = SOME; HISTORY = past(); S.list = "list";
    for (const m of MODS) { aboutSheet(m); sheet.querySelectorAll("details").forEach((d) => { d.open = true; }); check(sheet, `${look}/about`); closeSheet(); }
    for (const [name, open] of Object.entries({ turnon: () => preview([MODS.find((m) => !m.on)], true), trust: () => preview([MODS.find((m) => m.kind === "ingame")], true), add: addMods, take: takeOver, search: startSearch, profile: newProfile, dxvk: setUpDxvk })) { open(); check(sheet, `${look}/sheet-${name}`); closeSheet(); }
  }
  const out = {}; for (const [k, v] of Object.entries(bad)) out[k] = Object.entries(v).map(([key, set]) => `${key} [${set.size}: ${[...set].slice(0, 2).join(" ")}]`);
  set("look", "witch"); return out;
};
