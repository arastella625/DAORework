/* Reads a picture for the header: an .aseprite file with its layers and frames, or a GIF or PNG. It gives
   { width, height, times: [ms], layers: [{ name, frames: [canvas or null] }] }, or throws an Error worth showing.
   Aseprite's format: https://github.com/aseprite/aseprite/blob/main/docs/ase-file-specs.md */
const LIMIT = { bytes: 4e6, width: 2048, height: 64, frames: 64 };
const UNREADABLE = "DAORework couldn't read that picture. Your header is as it was.";
function blank(width, height) { return Object.assign(document.createElement("canvas"), { width, height }); }
function fits(width, height, frames) {
  if (height > LIMIT.height || width > LIMIT.width) throw new Error(`That picture is ${width} by ${height}. The header fits up to ${LIMIT.width} by ${LIMIT.height}.`);
  if (frames > LIMIT.frames) throw new Error(`That picture has ${frames} frames. The header plays up to ${LIMIT.frames}.`);
  if (!width || !height || !frames) throw new Error(UNREADABLE);
}
async function readPicture(file) {
  if (file.size > LIMIT.bytes) throw new Error("That file is over 4 MB, which is more than the header can use.");
  const data = await file.arrayBuffer();
  const view = new DataView(data), ase = data.byteLength > 128 && view.getUint16(4, true) === 0xA5E0;
  try { return ase ? await readAseprite(view) : await readFlat(data, file.type); }
  catch (e) { throw e instanceof RangeError || e.name !== "Error" ? new Error(UNREADABLE) : e; }
}
async function readFlat(data, type) { // a GIF's frames where the browser can split them, or the one picture
  const draw = (image, w, h) => { const c = blank(w, h); c.getContext("2d").drawImage(image, 0, 0); return c; };
  if (window.ImageDecoder && await ImageDecoder.isTypeSupported(type)) {
    const decoder = new ImageDecoder({ data, type });
    await decoder.tracks.ready; await decoder.completed;
    const count = decoder.tracks.selectedTrack.frameCount, frames = [], times = [];
    for (let i = 0; i < count; i++) {
      const { image } = await decoder.decode({ frameIndex: i });
      try {
        fits(image.displayWidth, image.displayHeight, count);
        frames.push(draw(image, image.displayWidth, image.displayHeight)); times.push((image.duration || 100000) / 1000);
      } finally { image.close(); }
    }
    return { width: frames[0].width, height: frames[0].height, times, layers: [{ name: "near", frames }] };
  }
  const image = await createImageBitmap(new Blob([data], { type }));
  fits(image.width, image.height, 1);
  return { width: image.width, height: image.height, times: [100], layers: [{ name: "near", frames: [draw(image, image.width, image.height)] }] };
}

async function inflate(bytes) {
  return new Uint8Array(await new Response(new Blob([bytes]).stream().pipeThrough(new DecompressionStream("deflate"))).arrayBuffer());
}
function readLayer(view, at, parents) { // type 0 is a picture, 1 a group; a hidden group hides what's in it
  const flags = view.getUint16(at, true), type = view.getUint16(at + 2, true), level = view.getUint16(at + 4, true);
  const length = view.getUint16(at + 16, true), name = new TextDecoder().decode(new Uint8Array(view.buffer, at + 18, length));
  const shown = !!(flags & 1) && (level ? parents[level - 1] : true);
  parents[level] = shown;
  if (type === 2 && shown) throw new Error("That file has a tilemap layer. Turn it into a normal layer in Aseprite, then try again.");
  return { name, opacity: view.getUint8(at + 12) / 255, shown: shown && type === 0, frames: [] };
}
function readPalette(view, at, palette) {
  const first = view.getUint32(at + 4, true), last = view.getUint32(at + 8, true);
  for (let i = first, p = at + 20; i <= last && i < 256; i++) {
    palette[i] = [0, 1, 2, 3].map((k) => view.getUint8(p + 2 + k));
    p += 6 + (view.getUint16(p, true) & 1 ? 2 + view.getUint16(p + 6, true) : 0);
  }
}
function paintCel(head, pixels, w, h) { // RGBA, grey and alpha, or the palette's numbers
  const c = blank(w, h), ctx = c.getContext("2d"), out = ctx.createImageData(w, h), step = head.depth / 8;
  for (let i = 0; i < w * h; i++) {
    const p = i * step, [r, g, b, a] = step === 4 ? pixels.subarray(p, p + 4) : step === 2 ? [pixels[p], pixels[p], pixels[p], pixels[p + 1]]
      : pixels[p] === head.clear ? [0, 0, 0, 0] : head.palette[pixels[p]] || [0, 0, 0, 0];
    out.data.set([r, g, b, a], i * 4);
  }
  ctx.putImageData(out, 0, 0);
  return c;
}
async function readCel(view, at, end, head, layers, frame) {
  const layer = layers[view.getUint16(at, true)], type = view.getUint16(at + 7, true);
  if (!layer?.shown) return;
  if (type === 1) { layer.frames[frame] = layer.frames[view.getUint16(at + 16, true)]; return; }
  if (type > 2) return;
  const w = view.getUint16(at + 16, true), h = view.getUint16(at + 18, true);
  if (!w || !h || w > LIMIT.width * 2 || h > LIMIT.height * 4) return;
  const raw = new Uint8Array(view.buffer, at + 20, end - at - 20);
  const whole = blank(head.width, head.height), ctx = whole.getContext("2d");
  ctx.globalAlpha = view.getUint8(at + 6) / 255 * (head.layerOpacity ? layer.opacity : 1);
  ctx.drawImage(paintCel(head, type === 2 ? await inflate(raw) : raw, w, h), view.getInt16(at + 2, true), view.getInt16(at + 4, true));
  layer.frames[frame] = whole;
}
async function readAseprite(view) {
  const u16 = (at) => view.getUint16(at, true), u32 = (at) => view.getUint32(at, true);
  const head = { width: u16(8), height: u16(10), depth: u16(12), layerOpacity: u32(14) & 1, clear: view.getUint8(28), palette: [] };
  const count = u16(6), times = [], layers = [], parents = [];
  fits(head.width, head.height, count);
  let at = 128;
  for (let f = 0; f < count; f++) {
    if (u16(at + 4) !== 0xF1FA) throw new Error(UNREADABLE);
    const next = at + u32(at), chunks = u32(at + 12) || u16(at + 6);
    times.push(u16(at + 8) || 100);
    for (let i = 0, c = at + 16; i < chunks; i++) {
      const size = u32(c), type = u16(c + 4);
      if (size < 6) throw new Error(UNREADABLE);
      if (type === 0x2004) layers.push(readLayer(view, c + 6, parents));
      if (type === 0x2019) readPalette(view, c + 6, head.palette);
      if (type === 0x2005) await readCel(view, c + 6, c + size, head, layers, f);
      c += size;
    }
    at = next;
  }
  const drawn = layers.filter((l) => l.shown && l.frames.some(Boolean)).map(({ name, frames }) => ({ name: name.trim().toLowerCase(), frames }));
  if (!drawn.length) throw new Error("That file has nothing to show. Check that a layer is visible in Aseprite.");
  return { width: head.width, height: head.height, times, layers: drawn };
}
