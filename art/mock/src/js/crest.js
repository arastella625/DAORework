/* Your crest (after 1.0, M9): a profile's own, from Art Pass 28's parts, in the look's colours. */
const SHAPES = { heater: "Heater", round: "Round", kite: "Kite", banner: "Banner" };
const SYMBOLS = { "oak-leaf": "Oak leaf", lantern: "Lantern", candle: "Candle", door: "Door", signpost: "Signpost", key: "Key", hammer: "Hammer", wheel: "Wheel" };
const PATTERNS = { plain: "Plain", pale: "Split down", fess: "Split across", bend: "Slanted", sinister: "Slanted back", quarterly: "Quartered", chevron: "Chevron", saltire: "Crossed", chief: "Top band", stripe: "Stripe" };
const CUTS = { // the part that takes the second colour, in a square over the shape (crest-divisions.json)
  pale: "50% 0,100% 0,100% 100%,50% 100%", fess: "0 50%,100% 50%,100% 100%,0 100%", bend: "0 0,100% 100%,0 100%", sinister: "100% 0,100% 100%,0 100%",
  quarterly: "50% 0,100% 0,100% 50%,50% 50%,50% 100%,0 100%,0 50%,50% 50%", chevron: "0 100%,50% 42%,100% 100%",
  saltire: "0 0,50% 50%,100% 0,100% 100%,50% 50%,0 100%", chief: "0 0,100% 0,100% 30%,0 30%", stripe: "36% 0,64% 0,64% 100%,36% 100%" };
const METALS = { heading: "Gold", text: "Silver" }, DYES = { accent: "The look's colour", accent2: "Its second colour", bg: "Dark" };
const CREST_PARTS = { shape: SHAPES, pattern: PATTERNS, symbol: SYMBOLS, metal: METALS, dye: DYES };
const CRESTS = {}; // by profile, once it's been changed

function crestFrom(name) { // the same name always makes the same crest, never a dark one on a dark window
  const h = hash(name), one = (of, n) => Object.keys(of)[(h >>> n) % Object.keys(of).length];
  return { shape: one(SHAPES, 0), pattern: one(PATTERNS, 3), symbol: one(SYMBOLS, 8), metal: one(METALS, 12), dye: one({ accent: 1, accent2: 1 }, 14), swap: ((h >>> 18) & 1) === 1 };
}
const crestOf = (profile) => CRESTS[profile] || crestFrom(profile);
const crestPart = (name, tint, at, spot = "") => `<i class="ink ${S.look === "korcari" ? "flat " : ""}m-crest-${name}-128" style="--w:${at}px;--h:${at}px;--t:var(--${tint});${spot}" aria-hidden="true"></i>`;
function crestArt(c, at) { // a metal beside a colour, and the symbol in whichever it doesn't sit on
  const sewn = c.shape === "banner", spot = `left:${at * .24}px;top:${at * (c.shape === "round" ? .24 : .2)}px`;
  const side = (field, symbol) => crestPart(sewn ? `banner-field-${c.symbol}` : `${c.shape}-field`, field, at)
    + (sewn ? crestPart(`charge-${c.symbol}-stitched`, symbol, at) : crestPart(`charge-${c.symbol}`, symbol, at * .52, spot));
  const [first, second] = c.swap ? [c.dye, c.metal] : [c.metal, c.dye];
  const other = CUTS[c.pattern] ? `<span style="clip-path:polygon(${CUTS[c.pattern]})">${side(second, first)}</span>` : "";
  return `<span class="arms" style="width:${at}px;height:${at}px">${side(first, second)}${other}${crestPart(`${c.shape}-rim`, "border-strong", at)}</span>`;
}

let making; // the crest on the sheet, until it's kept
function makeCrest() {
  making = { ...crestOf(S.profile) };
  const pick = (of, words, swatches) => `<fieldset class="pills"><legend>${words}</legend>${Object.entries(CREST_PARTS[of]).map(([key, label]) =>
    `<button type="button" class="${swatches ? "swatch" : ""}" data-act="crest" data-of="${of}" data-key="${key}" ${swatches ? `style="--c:var(--${key})" title="${label}" aria-label="${label}"` : ""}>${swatches ? "" : label}</button>`).join("")}</fieldset>`;
  ask(`Your crest for ${clean(S.profile)}`, [], { go: "Keep it", then: () => { CRESTS[S.profile] = making; drawShell(); route(); document.querySelector("[data-act=my-crest]")?.focus(); },
    body: `<div class="maker"><div class="made"><div id="made"></div><button class="btn" type="button" data-act="crest-again">Try another</button></div>
      <div>${pick("shape", "Shape")}${pick("pattern", "Pattern")}${pick("symbol", "Symbol")}<div class="dyes">${pick("metal", "Metal", true)}${pick("dye", "Colour", true)}<button class="btn" type="button" data-act="crest-swap">Swap them</button></div></div></div>` });
  showCrest();
}
function showCrest() {
  sheet.querySelector("#made").innerHTML = crestArt(making, 128);
  for (const b of sheet.querySelectorAll("[data-of]")) b.setAttribute("aria-pressed", making[b.dataset.of] === b.dataset.key);
}
const CREST_ACTS = {
  "my-crest": makeCrest,
  crest: (t) => { making[t.dataset.of] = t.dataset.key; showCrest(); },
  "crest-again": () => { making = crestFrom(String(Math.random())); showCrest(); },
  "crest-swap": () => { making.swap = !making.swap; showCrest(); },
};
