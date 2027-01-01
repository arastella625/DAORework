"""Step 2 of 2: writes sleeping-ridge.aseprite, the header DAORework comes with (ADR-0065 section 7), from the parts that
export_layers.py wrote. It stops if the parts put together don't look like the painting.
    python art/header/make_dragon.py
Python 3 with Pillow. The format: https://github.com/aseprite/aseprite/blob/main/docs/ase-file-specs.md"""
import os
import struct
import zlib

from PIL import Image, ImageChops

HERE = os.path.dirname(os.path.abspath(__file__))
PAINTED, SIZE = (4096, 256), (1024, 64)
# The owner's timing for one waking, in ms (2026-12-31). Before each, a nap that brings the sleep to 30, 50, 40 and 60 s:
# the closed eyes at both ends of a waking are 5 s of it.
WAKING = [("closed", 2500), ("barely", 260), ("half", 220), ("open", 1700), ("half", 70), ("closed", 110), ("half", 70),
          ("open", 1300), ("half", 240), ("barely", 320), ("closed", 2500)]
SLEEPS = [30_000, 50_000, 40_000, 60_000]
FADE = 29  # The owner's pick (2026-12-31): the rows the smoke fades in over, so it has no straight top edge.
FRAMES = [frame for sleep in SLEEPS for frame in [("closed", sleep - 5000), *WAKING]]


def painted(name):
    with open(os.path.join(HERE, "layers", name + ".bgra"), "rb") as f:
        return Image.frombytes("RGBA", PAINTED, f.read(), "raw", "BGRA")


def small(picture):
    return picture.convert("RGBa").resize(SIZE, Image.LANCZOS).convert("RGBA")  # Premultiplied, so edges take no dark rim.


def behind(dragon, ground):
    """The dragon with the rubble's share taken out: both are at 80% in the painting, where the dragon doesn't show
    through the rocks before it, and as two layers it would."""
    most = ground.getchannel("A").getextrema()[1]
    left = [round(255 * (1 - a / most) / (1 - a / 255)) for a in range(most + 1)]
    kept = ground.getchannel("A").point(left + [0] * (256 - len(left)))
    dragon.putalpha(ImageChops.multiply(dragon.getchannel("A"), kept))
    return dragon


def faded(far):
    """The hills and smoke, fading in from clear at the top, as the looks' own scenes do. The painting itself keeps its edge."""
    ramp = Image.new("L", SIZE, 255)
    for y in range(FADE):
        ramp.paste(round(255 * (y + 0.5) / FADE), (0, y, SIZE[0], y + 1))
    far.putalpha(ImageChops.multiply(far.getchannel("A"), ramp))
    return far


def chunk(kind, data):
    return struct.pack("<IH", len(data) + 6, kind) + data


def layer(name):
    raw = name.encode()
    return chunk(0x2004, struct.pack("<HHHHHHB3xH", 3, 0, 0, 0, 0, 0, 255, len(raw)) + raw)


def cel(index, picture, first):
    """A layer's picture in one frame, cut to what's painted; one drawn before links back to the frame it was first in."""
    if first is not None:
        return chunk(0x2005, struct.pack("<HhhBHh5xH", index, 0, 0, 255, 1, 0, first))
    box = picture.getchannel("A").getbbox()
    cut = picture.crop(box)
    return chunk(0x2005, struct.pack("<HhhBHh5xHH", index, box[0], box[1], 255, 2, 0, *cut.size) + zlib.compress(cut.tobytes(), 9))


def check(far, air, dragon, ground):
    together = small(painted("header"))
    for part in (far, air, dragon, ground):
        together.alpha_composite(part)
    # Shrinking first and stacking after rounds a few speck edges differently, so it counts pixels that are clearly off.
    off = ImageChops.difference(together.convert("RGB"), small(painted("whole")).convert("RGB")).split()
    clearly = sum(max(pixel) > 12 for pixel in zip(*(channel.tobytes() for channel in off)))
    print("Clearly unlike the painting:", clearly, "of", SIZE[0] * SIZE[1], "pixels")
    if clearly > SIZE[0] * SIZE[1] // 200:
        raise SystemExit("The parts don't add up to the painting.")


def build():
    ground = small(painted("ground"))
    still = {"far": small(painted("far")), "air": small(painted("air")), "ground": ground}
    dragons = {stage: behind(small(painted("dragon-" + stage)), ground) for stage in ("closed", "barely", "half", "open")}
    check(still["far"], still["air"], dragons["closed"], ground)
    still["far"] = faded(still["far"])
    names, first, body = ["far", "air", "dragon", "ground"], {}, b""
    for at, (stage, ms) in enumerate(FRAMES):
        chunks = [layer(name) for name in names] if at == 0 else []
        for index, name in enumerate(names):
            key = (name, stage) if name == "dragon" else name
            chunks.append(cel(index, dragons[stage] if name == "dragon" else still[name], first.get(key)))
            first.setdefault(key, at)
        data = b"".join(chunks)
        body += struct.pack("<IHHH2xI", len(data) + 16, 0xF1FA, len(chunks), ms, len(chunks)) + data
    head = struct.pack("<IHHHHHIH8xB3xHBBhhHH84x", len(body) + 128, 0xA5E0, len(FRAMES), *SIZE, 32, 1, 100, 0, 0, 1, 1, 0, 0, 16, 16)
    path = os.path.join(HERE, "sleeping-ridge.aseprite")
    with open(path, "wb") as f:
        f.write(head + body)
    print("Wrote", len(head + body), "bytes,", len(FRAMES), "frames,", sum(ms for _, ms in FRAMES) / 1000, "s:", path)


if __name__ == "__main__":
    build()
