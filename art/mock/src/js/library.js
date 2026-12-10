/* The mods: a few, or 70 shaped as a real player's library is. */
const SOME = [
  { id: "hairs-1", name: "Additional Hairs (Part 1)", kind: "override", on: true, adds: { hairstyles: 12 }, pics: [[1, "hair", 320, 200], [4, "hair", 320, 200]], desc: "Twelve new hairstyles for humans and elves, from short crops to long braids, each with its own colours in the character creator.", author: "Example author", from: "Additional Hairs Part 1-1203-2-0.zip", files: "214 files, 38 MB" },
  { id: "hairs-2", name: "Additional Hairs (Part 2)", kind: "override", on: true, adds: { hairstyles: 9 }, pics: [[2, "hair", 320, 200]], desc: "Nine more hairstyles in the same style as Part 1, with dwarf versions of four of them.", author: "Example author", from: "Additional Hairs Part 2-1204-2-0.zip", files: "160 files, 29 MB" },
  { id: "hair-pack", name: "Hair Pack", kind: "override", on: true, adds: { hairstyles: 24 }, pics: [[0, "hair", 200, 300], [3, "hair", 320, 200]], desc: "A large set of hairstyles gathered into one download, all added to the character creator.", author: "Example author", from: "Hair Pack-2211-1-1.7z", files: "402 files, 71 MB" },
  { id: "arr", name: "Arr-presets", kind: "override", on: true, adds: { faces: 3, colours: 8 }, pics: [[3, "hair", 320, 200]], desc: "Three ready-made faces and eight skin and eye colours to start a character from.", author: "Example author", from: "Arr-presets-880-1-0.zip", files: "36 files, 4 MB" },
  { id: "eyes", name: "Better Eyes - Silver", kind: "override", on: true, adds: { uncounted: true }, pics: [[2, "eye", 320, 200]], desc: "Sharper eyes with a silver ring, for every race.", author: "", from: "Better Eyes Silver-512-1-0.zip", files: "18 files, 6 MB" },
  { id: "lashes", name: "Better Lashes", kind: "override", on: false, adds: null, pics: [[1, "eye", 120, 120]], desc: "Softer, finer eyelashes on every character.", author: "", from: "Better Lashes-610-1-0.zip", files: "4 files, 2 MB" },
  { id: "sharper", name: "Sharper Faces", kind: "override", on: false, adds: null, options: { textures: ["high", "medium"] }, pick: {}, pics: [[0, "hair", 320, 200]], desc: "Clearer skin for everyone you meet, in two sizes: high for a strong graphics card, medium for the rest.", author: "Example author", from: "Sharper Faces-940-1-2.zip", files: "96 files, 210 MB" },
  { id: "bdm", name: "BDM", kind: "override", on: true, adds: null, pics: [], desc: "", author: "", from: "BDM.zip", files: "51 files, 12 MB" },
  { id: "dog", name: "Extra Dog Slot v1.41", kind: "addin", on: true, adds: null, pics: [], warn: "2 files are already in your game", quests: true, desc: "Lets your dog join the party as a fifth member.", author: "Example author", from: "Extra Dog Slot v1.41.dazip", files: "1 add-in, 3 MB" },
  { id: "party", name: "Party Slots v2", kind: "addin", on: true, adds: null, pics: [], quests: true, desc: "Lets you take more companions into the field at once.", author: "Example author", from: "Party Slots v2.dazip", files: "1 add-in, 1 MB" },
  { id: "daolib", name: "DAO Lib", kind: "ingame", on: true, adds: null, pics: [], desc: "A shared library that other mods need to run inside the game.", author: "", from: "DAO Lib.zip", files: "9 files, 2 MB" },
  { id: "upscaler", name: "Upscaler Overlay", kind: "ingame", on: false, adds: null, pics: [], warn: "Needs DAO Lib", desc: "Sharper picture on large screens, run inside the game.", author: "", from: "Upscaler Overlay.zip", files: "6 files, 9 MB" },
];
const KIND = { addin: "Add-in", override: "Override mod", ingame: "Runs in the game" };
/* 70 mods with the names a real library has (tests/DAORework.App.Tests/RealScaleLibrary.cs). None of them are real. */
const NAMES = {
  override: "Big Texture Pack|commoner--a little leg|heavy armor a little leg|medium armors--a little leg|light armor-a little leg-mainv2|female enchanter robes--little leg|replacement apprentice robes a little leg|mage_robes--a little leg|Additional Hairs (Part 1)|Additional Hairs (Part 2)|Ren Hairstyles|Ren Hairstyles2|More_Hairstyles|HAIRSTYLE PACK NEW|HAIRSTYLE PACK Vol|Haircolors|colorful hair basic-reworked|rules_core|talent_singletarget|tsm_one_jowan|Sleep_until_Dawn_bugfix2_2|Better Skies|Forest Retexture|Mage Staves|Clouds Remade|arr-presets|BDM|Better Eyes - Silver|Cosmetics Eyes v1|Cosmetics Presets v1|Cosmetics Skins OLD|CBG|celtic skin|Chargenmorphcfg|Companion Gifts|companion talk everytime|Faces by Someone|Fantasy|Fantasy Sun|Eyeshadow Collection|Eyes DAO|headdress and more ALL-IN-ONE|JB9|Lord Subtle|LOTC's Eye Textures|Makeup|Meine DAO Skins|My TINTS|NEW SKINS 1|NEW SKINS 2|NewTex by MB|next part|Fix for Oghren|Presets with Longer Lashes|Replace Default Colors|RINGMOD|Schwarzalbenheim|skin mask|Videos|ZDF|Better Lashes|Stud Armour|__MACOSX|loose",
  addin: "Item Pack|Dye Kit|Tactics Slots|Party Slots v2|Extra Dog Slot v1.41",
  ingame: "Upscaler Overlay",
};
const ON = ["Item Pack", "Companion Gifts", "Dye Kit", "Tactics Slots", "Better Skies", "Forest Retexture", "Mage Staves"];
const WARNED = { "Extra Dog Slot v1.41": "2 files are already in your game", "Party Slots v2": "The game already lists it", "Upscaler Overlay": "Its program isn't trusted yet" };
const REAL = Object.entries(NAMES).flatMap(([kind, names]) => names.split("|").map((name) => {
  const h = hash(name), hair = /hair/i.test(name), face = /eye|preset|face|lash|skin|makeup/i.test(name);
  return { id: `real-${h}`, name, kind, on: ON.includes(name), desc: "", author: "", from: `${name}.zip`,
    adds: hair ? { hairstyles: 3 + h % 20 } : /preset|face/i.test(name) ? { faces: 1 + h % 6 } : null,
    pics: hair || face ? [[h % 12, face && !hair ? "eye" : "hair", 320, 200]] : [],
    warn: WARNED[name], quests: /Party Slots|Dog Slot/.test(name), files: `${40 + h % 200} files, ${2 + h % 60} MB` };
})).sort((a, b) => a.name.localeCompare(b.name));
const LIBRARIES = { some: SOME, real: REAL, none: [] };
let MODS = [...SOME]; // a copy, as mods are added to it
const addsList = (m) => Object.entries(m.adds).map(([what, n]) => `${n} ${what}`);
const addsText = (m) => !m.adds ? "" : `<span class="adds">Adds ${m.adds.uncounted ? "to character creation" : addsList(m).join(" and ")}</span>`;
/* What a mod adds, by whom it's for (P2.11-16). Its file names say both; these are made up. */
const WHO = [["Human women", "hf"], ["Elf women", "ef"], ["Human men", "hm"], ["Elf men", "em"]];
const addsFor = (m) => Object.entries(m.adds).flatMap(([what, n]) => WHO.map(([who, code], i) => {
  const count = Math.floor(n / 4) + (i < n % 4), letter = m.id.charAt(0);
  return [what, who, count, Array.from({ length: count }, (_, k) => `${code}_${what === "hairstyles" ? "har" : "hed"}_${letter}${k + 1}`).join(", ")];
})).filter((row) => row[2]);
