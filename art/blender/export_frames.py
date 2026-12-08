"""Pass 29's window kit, its frames, as masks. export_all.py calls export() after frames.blend's render_frames.py has
rendered each piece into renders/frames/.

A frame is cut for a nine-slice: its four corners and, between them, the middle period of each edge, so the window
draws the corners as they are and repeats that period along each side (whole periods, eased to fit). Written as
frame-<piece>@<corner>.png and @<corner>@2x.png, three corners wide and tall: card and panel at 16, sheet at 24.
An edge (the header's lower edge, the change banner's) is its middle period, which the window repeats across its
width: edge-<piece>@<height>.png and @2x. The divider is two masks at its height, 12: divider-knot, its middle with
the rule running through it, and divider-rule, one period of rule, repeated out from the knot either side.

Before writing, each cut is checked: a period laid after itself must meet as smoothly as its own neighbouring pixel
columns do (to within the backdrops' limit), or the window would show a seam where one repeat ends and the next
begins."""
import numpy as np

K = 1.5  # how strongly light and shade are kept: the clasp's, the window's other small iron
SEAM = 0.006  # how much more a repeat's join may differ than its neighbouring columns do (the backdrops' limit)
PIECES = {  # piece: (kind, its period at 100%, the render its surface is shaded against)
    "frame-card": ("frame", 16, "frame-card"),
    "frame-panel": ("frame", 16, "frame-card"),  # gilt, toned as the card's gilt
    "frame-sheet": ("frame", 24, "frame-sheet"),
    "edge-header": ("edge", 16, "frame-card"),
    "edge-change-banner": ("edge", 24, "frame-sheet"),  # iron, toned as the sheet's iron
    "divider": ("divider", 16, "frame-card"),
}


def seamless(tile, name):
    """Stops the export if the tile's last column meets its first worse than its own columns meet each other
    (render noise alone differs a level or so)."""
    a = tile[..., 0] * tile[..., 3]  # premultiplied grey, so a seam in the shape counts as well as one in the shade
    inside = np.abs(np.diff(a, axis=1)).mean()
    join = np.abs(a[:, -1] - a[:, 0]).mean()
    if join > inside + SEAM:
        raise ValueError(f"{name}: a repeat's join differs {join:.4f} where its own columns differ {inside:.4f}")


def cuts(kind, period, mask, scale):
    """The parts the window draws, as (suffix, image, the parts of it that repeat, each along its width)."""
    p = period * scale
    if kind == "frame":
        n = mask.shape[0]
        keep = np.r_[0:p, 2 * p:3 * p, n - p:n]  # a corner, the middle period, a corner
        sides = [mask[:p, 2 * p:3 * p], mask[n - p:, 2 * p:3 * p],
                 np.rot90(mask[2 * p:3 * p, :p]), np.rot90(mask[2 * p:3 * p, n - p:])]
        return [("", mask[keep][:, keep], sides)]
    if kind == "edge":
        return [("", mask[:, 2 * p:3 * p], [mask[:, 2 * p:3 * p]])]
    rule = mask[:, p:2 * p]  # the divider: the knot from 2 to 6 periods, a period of rule from the far left
    return [("-knot", mask[:, 2 * p:6 * p], []), ("-rule", rule, [rule])]


def export(load, middle, make_mask, write_png):
    """Writes every piece at 1x and 2x with export_all.py's own load, middle, make_mask and write_png. A piece is
    shaded against the render that first wears its surface (ADR-0052 §3), so the gilt is one tone on a card, a panel,
    the header and the divider, and the iron one tone on a sheet and the change banner."""
    written = []
    for piece, (kind, period, toned_as) in PIECES.items():
        rgba, ref = load(f"frames/{piece}"), middle(f"frames/{toned_as}")
        h, w = rgba.shape[:2]
        size = period if kind == "frame" else h // 8  # renders are 8 pixels to one at 100%
        for scale, suffix in ((1, ""), (2, "@2x")):
            mask = make_mask(rgba, K, ref, w // 8 * scale, h // 8 * scale)
            for part, image, repeats in cuts(kind, period, mask, scale):
                for repeat in repeats:
                    seamless(repeat, f"{piece}{part}{suffix}")
                write_png(image, f"{piece}{part}@{size}{suffix}")
                written.append(f"{piece}{part}@{size}{suffix}")
    return written
