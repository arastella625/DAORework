"""Writes a mask as a grey PNG with alpha, two bytes a pixel. Blender saves four, as it can't save grey with alpha; the
masks come out some 40% smaller this way, pixel for pixel the same."""
import struct
import zlib

import numpy as np

SIGNATURE = b"\x89PNG\r\n\x1a\n"


def encode(mask):
    """The PNG's bytes, from a mask of floats (height, width, red-green-blue-alpha), top row first."""
    if (mask[..., 0] != mask[..., 1]).any() or (mask[..., 1] != mask[..., 2]).any():
        raise ValueError("a mask has colour in it, and masks are grey")
    pixels = np.rint(np.clip(mask[..., [0, 3]], 0, 1) * 255).astype(np.int16)
    pixels[pixels[..., 1] == 0] = 0  # nothing shows there, so its grey needn't be kept
    height, width = pixels.shape[:2]
    header = struct.pack(">IIBBBBB", width, height, 8, 4, 0, 0, 0)  # eight bits each, grey with alpha
    packed = min((zlib.compress(b"".join(rows), 9) for rows in (filtered(pixels), filtered(pixels, True))), key=len)
    return SIGNATURE + chunk(b"IHDR", header) + chunk(b"IDAT", packed) + chunk(b"IEND", b"")


def filtered(pixels, plain=False):
    """Each row as the difference from its neighbours that leaves least to pack, as the PNG standard suggests, or plain."""
    height, width = pixels.shape[:2]
    up = np.zeros(width * 2, np.int16)
    for row in pixels.reshape(height, -1):
        if plain:
            yield b"\0" + row.astype(np.uint8).tobytes()
            continue
        left = np.concatenate([[0, 0], row[:-2]])
        corner = np.concatenate([[0, 0], up[:-2]])
        tries = [(row - guess) & 255 for guess in (0, left, up, (left + up) // 2, paeth(left, up, corner))]
        best = min(range(5), key=lambda i: np.where(tries[i] > 127, 256 - tries[i], tries[i]).sum())
        yield bytes([best]) + tries[best].astype(np.uint8).tobytes()
        up = row


def paeth(left, up, corner):
    """Whichever neighbour is nearest to left + up - corner (PNG's fifth filter)."""
    guess = left + up - corner
    a, b, c = abs(guess - left), abs(guess - up), abs(guess - corner)
    return np.where((a <= b) & (a <= c), left, np.where(b <= c, up, corner))


def chunk(kind, data):
    return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
