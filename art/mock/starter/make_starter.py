"""Writes header-starter.aseprite, a small header for anyone to open in Aseprite and paint over: a boat on a night
lake, 256 by 32, eight frames. Its layers show how the header moves them: far and near and air drift past at their own
pace and repeat, so each meets itself at its edges; "boat" is any other name, so it stays in the middle.
    python art/mock/starter/make_starter.py
Plain Python 3, no packages. The format: https://github.com/aseprite/aseprite/blob/main/docs/ase-file-specs.md"""
import math
import os
import random
import struct
import zlib

W, H, FRAMES, MS = 256, 32, 8, 130
SKY = {"ridge": "4a3d6b", "ridge_lit": "6b5a92", "water": "2a2148", "crest": "7565ab", "fly": "ffe08a", "fly_dim": "a8864a"}
BOAT = {"#": "5b3a22", "=": "85562f", "-": "c8a15a", "|": "6b4a2c", "s": "d8ccb0", "d": "b3a487", "*": "ffd27a", "o": "ffb347"}
PICTURE = """
...........|............
...........|s...........
...........|ss..........
.........d.|sss.........
........dd.|ssss........
.......ddd.|sssss.......
......dddd.|ssssss......
.....ddddd.|sssssss.....
....dddddd.|ssssssss....
...........|............
...........|..........o.
--=========|==========*-
.-====================-.
..--================--..
....################....
......############......
""".split()


def rgba(colour, alpha=255):
    return bytes.fromhex(colour) + bytes([alpha])


class Picture:
    def __init__(self):
        self.px = bytearray(W * H * 4)

    def dot(self, x, y, colour, alpha=255):
        if 0 <= y < H:
            at = (y * W + x % W) * 4
            self.px[at:at + 4] = rgba(colour, alpha)


def far():
    """Hills on the far shore, the same at both edges."""
    p = Picture()
    for x in range(W):
        t = 2 * math.pi * x / W
        height = 9 + 4 * math.sin(2 * t) + 2.5 * math.sin(5 * t + 1) + 1.2 * abs(math.sin(13 * t))
        top = int(27 - height)
        for y in range(top, 28):
            p.dot(x, y, SKY["ridge_lit" if y == top or (y == top + 1 and x % 3 == 0) else "ridge"])
    return p


def near():
    """The lake, its crests catching the light."""
    p = Picture()
    for x in range(W):
        top = 27 + round(.9 * math.sin(2 * math.pi * x / 32))
        for y in range(top, H):
            p.dot(x, y, SKY["crest" if y == top and x % 32 < 14 else "water"])
        if x % 64 in range(40, 47):
            p.dot(x, 30, SKY["crest"])
    return p


def boat(frame):
    """It bobs a pixel, and its lantern flickers."""
    p, down, lit = Picture(), frame in (2, 3, 4, 5), "*" if frame % 3 else "o"
    for y, row in enumerate(PICTURE):
        for x, mark in enumerate(row):
            if mark != ".":
                p.dot(x + 116, y + 13 + down, BOAT[lit if mark in "*o" else mark])
    return p


def air(frame):
    """Fireflies, each bright for part of the loop."""
    p, rng = Picture(), random.Random(7)
    for _ in range(13):
        x, y, turn = rng.randrange(W), rng.randrange(7, 25), rng.randrange(FRAMES)
        glow = (frame - turn) % FRAMES
        if glow < 5:
            p.dot(x, y - (glow > 2), SKY["fly" if glow in (1, 2, 3) else "fly_dim"])
    return p


def chunk(kind, data):
    return struct.pack("<IH", len(data) + 6, kind) + data


def layer(name):
    raw = name.encode()
    return chunk(0x2004, struct.pack("<HHHHHHB3xH", 3, 0, 0, 0, 0, 0, 255, len(raw)) + raw)


def palette():
    colours = ["000000", *SKY.values(), *BOAT.values()]
    data = struct.pack("<III8x", len(colours), 0, len(colours) - 1)
    return chunk(0x2019, data + b"".join(struct.pack("<H", 0) + rgba(c) for c in colours))


def cel(index, picture, frame, same):
    """A layer's picture in one frame; a layer that never changes links back to its first."""
    start = struct.pack("<HhhBHh5x", index, 0, 0, 255, 1 if same and frame else 2, 0)
    if same and frame:
        return chunk(0x2005, start + struct.pack("<H", 0))
    return chunk(0x2005, start + struct.pack("<HH", W, H) + zlib.compress(bytes(picture.px), 9))


def build():
    layers = [("far", lambda f: far(), True), ("boat", boat, False), ("near", lambda f: near(), True), ("air", air, False)]
    body = b""
    for f in range(FRAMES):
        chunks = [palette(), *(layer(name) for name, _, _ in layers)] if f == 0 else []
        chunks += [cel(i, paint(f), f, same) for i, (_, paint, same) in enumerate(layers)]
        data = b"".join(chunks)
        body += struct.pack("<IHHH2xI", len(data) + 16, 0xF1FA, len(chunks), MS, len(chunks)) + data
    head = struct.pack("<IHHHHHIH8xB3xHBBhhHH84x", len(body) + 128, 0xA5E0, FRAMES, W, H, 32, 1, MS, 0, 15, 1, 1, 0, 0, 16, 16)
    assert len(head) == 128, len(head)
    path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "header-starter.aseprite")
    with open(path, "wb") as f:
        f.write(head + body)
    print("WROTE", len(head + body), "bytes,", path)


if __name__ == "__main__":
    build()
