/* Small drawings and made-up pictures, standing in until their own art is placed (Art Pass 31's icons, M1 and M3). */
const I = {
  hair: '<path d="M4 20c0-9 3-15 8-15s8 6 8 15M8 20c0-6 1-10 4-10s4 4 4 10" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round"/>',
  face: '<path d="M5 6c3-2 11-2 14 0 0 8-3 14-7 14S5 14 5 6z" fill="none" stroke="currentColor" stroke-width="1.8"/><path d="M9 11h1.5M13.5 11H15" stroke="currentColor" stroke-width="1.8" stroke-linecap="round"/>',
  colour: '<path d="M12 3s6 7 6 11a6 6 0 0 1-12 0c0-4 6-11 6-11z" fill="none" stroke="currentColor" stroke-width="1.8"/>',
  mirror: '<ellipse cx="12" cy="9" rx="6" ry="7" fill="none" stroke="currentColor" stroke-width="1.8"/><path d="M12 16v6M9 22h6" stroke="currentColor" stroke-width="1.8" stroke-linecap="round"/>',
  warn: '<path d="M12 3l10 18H2z" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"/><path d="M12 10v5M12 18v.5" stroke="currentColor" stroke-width="2" stroke-linecap="round"/>',
  knot: '<path d="M4 12c4-8 12 8 16 0M4 12c4 8 12-8 16 0" fill="none" stroke="currentColor" stroke-width="1.8"/>',
  quest: '<path d="M6 3h10l3 3v15H6z M9 9h7M9 13h7M9 17h4" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linejoin="round"/><path d="M15 2l5 6" stroke="currentColor" stroke-width="1.6"/>',
};
const icon = (k, cls = "") => `<svg class="${cls}" viewBox="0 0 24 24" aria-hidden="true">${I[k]}</svg>`;
/* A crest for a mod with no picture: its kind's banner, its field divided by the mod's name so no two look alike. */
const DIVS = [
  (a, b) => a,
  (a, b) => `linear-gradient(90deg, ${a} 50%, ${b} 50%)`,
  (a, b) => `linear-gradient(180deg, ${a} 44%, ${b} 44%)`,
  (a, b) => `linear-gradient(135deg, ${a} 50%, ${b} 50%)`,
  (a, b) => `linear-gradient(45deg, ${a} 50%, ${b} 50%)`,
  (a, b) => `conic-gradient(at 50% 44%, ${a} 0 25%, ${b} 0 50%, ${a} 0 75%, ${b} 0)`,
  (a, b) => `conic-gradient(from 225deg at 50% 40%, ${b} 0 90deg, ${a} 0)`,
];
const BANNER = { addin: "add-in-key", override: "override-hammer", ingame: "runs-in-the-game-wheel" };
function hash(s) { let h = 2166136261; for (const c of s) { h ^= c.charCodeAt(0); h = Math.imul(h, 16777619); } return h >>> 0; }
function crest(m, size, clip, at) {
  const h = hash(m.name), a = "color-mix(in srgb, var(--metal) 72%, var(--raised))", b = "color-mix(in srgb, var(--accent) 62%, var(--metal))";
  const [f1, f2] = (h >> 4) & 1 ? [a, b] : [b, a];
  const field = S.look === "korcari" ? "var(--heading)" : DIVS[h % DIVS.length](f1, f2);
  return ink(`mark-banner-${BANNER[m.kind]}`, size, field, { clip, at });
}

/* Stand-ins for a mod's own screenshots: a portrait with a hairstyle, or an eye. Not themed: they're the mod's pictures. */
function picture(seed, kind, w = 320, h = 200) {
  const pal = [["#3b4a3f", "#16201a", "#d9b494", "#5a3a22"], ["#4a3b52", "#1b1420", "#e2c2a5", "#a7642c"], ["#2e3f52", "#10161f", "#c99a7b", "#1d1a19"], ["#52433a", "#1c1512", "#e8cdb4", "#c9b48a"]][seed % 4];
  const cx = w / 2, cy = h * .56, r = Math.min(w, h) * .23;
  let body;
  if (kind === "eye") {
    body = `<ellipse cx="${cx}" cy="${h / 2}" rx="${w * .32}" ry="${h * .17}" fill="${pal[2]}"/><circle cx="${cx}" cy="${h / 2}" r="${h * .14}" fill="#9aa7b3"/><circle cx="${cx}" cy="${h / 2}" r="${h * .06}" fill="#0b0b0b"/><circle cx="${cx - h * .04}" cy="${h / 2 - h * .05}" r="${h * .025}" fill="#fff"/><path d="M${cx - w * .34} ${h / 2}Q${cx} ${h * .18} ${cx + w * .34} ${h / 2}" fill="none" stroke="#1a1210" stroke-width="5"/>`;
  } else {
    const hair = [
      `<path d="M${cx - r * 1.25} ${cy + r * 1.9}C${cx - r * 1.5} ${cy - r * 1.6} ${cx + r * 1.5} ${cy - r * 1.6} ${cx + r * 1.25} ${cy + r * 1.9}Z" fill="${pal[3]}"/>`,
      `<path d="M${cx - r * 1.08} ${cy}C${cx - r * 1.1} ${cy - r * 1.5} ${cx + r * 1.1} ${cy - r * 1.5} ${cx + r * 1.08} ${cy}C${cx + r * .7} ${cy - r * .7} ${cx - r * .7} ${cy - r * .7} ${cx - r * 1.08} ${cy}Z" fill="${pal[3]}"/><circle cx="${cx}" cy="${cy - r * 1.25}" r="${r * .45}" fill="${pal[3]}"/>`,
      `<path d="M${cx - r * 1.1} ${cy + r * .2}C${cx - r * 1.2} ${cy - r * 1.4} ${cx + r * 1.2} ${cy - r * 1.4} ${cx + r * 1.1} ${cy + r * .2}L${cx + r * .9} ${cy - r * .4}L${cx - r * .9} ${cy - r * .4}Z" fill="${pal[3]}"/><path d="M${cx + r * .9} ${cy}q${r * .5} ${r} 0 ${r * 2}" stroke="${pal[3]}" stroke-width="${r * .35}" fill="none" stroke-linecap="round"/>`,
    ][seed % 3];
    body = `${seed % 3 === 0 ? hair : ""}<ellipse cx="${cx}" cy="${cy + r * 2.1}" rx="${r * 1.6}" ry="${r * 1.1}" fill="${pal[1]}"/><ellipse cx="${cx}" cy="${cy}" rx="${r * .82}" ry="${r}" fill="${pal[2]}"/>${seed % 3 ? hair : ""}`;
  }
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="0 0 ${w} ${h}"><defs><radialGradient id="g" cx=".5" cy=".4" r=".8"><stop offset="0" stop-color="${pal[0]}"/><stop offset="1" stop-color="${pal[1]}"/></radialGradient></defs><rect width="${w}" height="${h}" fill="url(#g)"/>${body}</svg>`;
  return "data:image/svg+xml;charset=utf-8," + encodeURIComponent(svg);
}

/* A deckled (torn paper) edge for the lead picture, the same every time. */
(function deckle() {
  let s = 7; const rnd = () => (s = (s * 16807) % 2147483647) / 2147483647;
  const pts = [], n = 60, j = 1.4;
  for (let i = 0; i <= n; i++) pts.push([i * 100 / n, rnd() * j]);
  for (let i = 0; i <= n * .6; i++) pts.push([100 - rnd() * j, i * 100 / (n * .6)]);
  for (let i = n; i >= 0; i--) pts.push([i * 100 / n, 100 - rnd() * j]);
  for (let i = n * .6; i >= 0; i--) pts.push([rnd() * j, i * 100 / (n * .6)]);
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 100" preserveAspectRatio="none"><polygon fill="#000" points="${pts.map(p => p.join(",")).join(" ")}"/></svg>`;
  document.documentElement.style.setProperty("--deckle", `url("data:image/svg+xml;charset=utf-8,${encodeURIComponent(svg)}")`);
  const rune = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 56 10"><path d="M28 1L32 5L28 9L24 5Z M18 2V8 M15 5H21 M38 2V8 M35 3L41 7 M10 5H13 M43 5H46" stroke="#000" stroke-width="1.2" fill="none"/></svg>`;
  document.documentElement.style.setProperty("--rune", `url("data:image/svg+xml;charset=utf-8,${encodeURIComponent(rune)}")`);
})();
