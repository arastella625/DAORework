"""Pass 26's backdrops as masks (ADR-0055). export_all.py calls export() after atmosphere.blend's
render_backdrops.py has rendered every layer into renders/backdrops/<look>-<layer>.png.

Each layer becomes export/backdrop-<look>-<layer>@64.png and @64@2x.png: one tile of a band the app repeats sideways
behind the header, 64 tall (1024 by 64, and 2048 by 128 at 2x), grey with alpha like every mask, shaded against a
fixed middle (a render brightness of 0.5) as Pass 22's scenes are, not against a median. The export stops if a tile
doesn't meet itself at its seam (the render goes MARGIN pixels past the tile's right edge, which must be its left edge
again) or if a look's three 2x layers come to more than BUDGET bytes."""
import os

import numpy as np

LOOKS, LAYERS = ("witch", "blood", "fade"), ("far", "near", "air")
HEIGHT, MARGIN = 64, 256  # the band's height in device-independent pixels; what's rendered past the tile (2x pixels)
BUDGET = 600_000  # a look's three layers at 2x (ADR-0055)
MIDDLE, SEAM = 0.5, 0.006  # what 50% grey stands for; the most a seam may differ (8 px blocks, on average)


def blocks(a, k=8):
    """8 by 8 pixel means: render noise averages out, a real seam doesn't."""
    h, w = a.shape[0] // k * k, a.shape[1] // k * k
    return a[:h, :w].reshape(h // k, k, w // k, k, -1).mean((1, 3))


def tile(render, name):
    """The render without its margin, after checking that the margin is the tile's start again."""
    width = render.shape[1] - MARGIN
    step = float(np.abs(blocks(render[:, width:]) - blocks(render[:, :MARGIN])).mean())
    if step > SEAM:
        raise ValueError(f"backdrop {name} doesn't meet itself at its seam ({step:.3f} on average, {SEAM} allowed)")
    return render[:, :width]


def export(load, make_mask, write_png):
    """Writes every look's layers at 1x and 2x with export_all.py's own load, make_mask and write_png."""
    written = []
    for look in LOOKS:
        total = 0
        for layer in LAYERS:
            rgba = tile(load(os.path.join("backdrops", f"{look}-{layer}")), f"{look}-{layer}")
            base = f"backdrop-{look}-{layer}@{HEIGHT}"
            for h, name in ((HEIGHT, base), (2 * HEIGHT, f"{base}@2x")):
                size = write_png(make_mask(rgba, 1.0, MIDDLE, h * rgba.shape[1] // rgba.shape[0], h), name)
                total += size if h == 2 * HEIGHT else 0
                written.append(name)
        if total > BUDGET:
            raise ValueError(f"backdrop {look}'s layers come to {total // 1000} KB at 2x, over {BUDGET // 1000} KB")
    return written
