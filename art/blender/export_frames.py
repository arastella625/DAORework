"""The window kit as masks: Pass 29's frames and Pass 30's controls. export_all.py calls export() after frames.blend's
render_frames.py has rendered each piece into renders/frames/.

A frame is cut for a nine-slice: its four corners and, between them, the middle period of each edge, so the window
draws the corners as they are and repeats that period along each side (whole periods, eased to fit). Written as
frame-<piece>@<corner>.png and @<corner>@2x.png, three corners wide and tall: card and panel at 16, sheet at 24.
An edge (the header's lower edge, the change banner's) is its middle period, which the window repeats across its
width: edge-<piece>@<height>.png and @2x. The divider is two masks at its height, 12: divider-knot, its middle with
the rule running through it, and divider-rule, one period of rule, repeated out from the knot either side.

Each control is drawn twice, gilt for cards and the window and iron for sheets (the owner's pick: a control follows its
frame), and written as <control>-gilt or -iron at its size. Buttons are cut as frames are, at 8. The open tab's marker
is cut as the divider is (tab-<surface>-knot and -rule, at 8). The scrollbar's thumb and the progress band's groove
are three-slices: their two ends and the middle period between, along their longer side. The rest (the switch's
groove and knob, the check box and tick, the radio button's ring, the chevron, and radio-dot, a chosen radio button's
stone, the same in both) are drawn whole at their one size.

Before writing, each cut is checked: a period laid after itself must meet as smoothly as its own neighbouring pixel
columns do (to within the backdrops' limit), or the window would show a seam where one repeat ends and the next
begins; and the period beside each corner (and right of the knot) must match the one cut, or a corner would meet its
edge with a step. A render that isn't the length its rig builds (five periods, the divider and tab eight) stops it
too."""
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
CONTROLS = {  # as rig_controls.py builds them: (kind, period; 0 for a piece drawn whole)
    "button": ("frame", 8), "button-main": ("frame", 8), "tab": ("divider", 8), "scroll-thumb": ("bar", 8),
    "progress": ("bar", 8), "switch-groove": ("fixed", 0), "switch-knob": ("fixed", 0), "check-box": ("fixed", 0),
    "check-tick": ("fixed", 0), "radio-ring": ("fixed", 0), "chevron": ("fixed", 0),
}
PIECES.update({f"{control}-{surface}": (kind, period, toned_as) for surface, toned_as in (("gilt", "frame-card"),
               ("iron", "frame-sheet")) for control, (kind, period) in CONTROLS.items()})
PIECES["radio-dot"] = ("fixed", 0, "radio-dot")  # stone alone, toned as itself
LONG = {"frame": 5, "edge": 5, "divider": 8, "bar": 5}  # periods along a render's longer side, as its rig builds it


def seamless(tile, name):
    """Stops the export if the tile's last column meets its first worse than its own columns meet each other
    (render noise alone differs a level or so)."""
    a = tile[..., 0] * tile[..., 3]  # premultiplied grey, so a seam in the shape counts as well as one in the shade
    inside = np.abs(np.diff(a, axis=1)).mean()
    join = np.abs(a[:, -1] - a[:, 0]).mean()
    if join > inside + SEAM:
        raise ValueError(f"{name}: a repeat's join differs {join:.4f} where its own columns differ {inside:.4f}")


def alike(a, b, name):
    """Stops the export if two cuts the window lays end to end differ by more than render noise. Each is taken as its
    profile across the edge (every row's mean along the repeat), so noise, which differs pixel to pixel, averages out
    and a real step, which shifts a whole row, doesn't (as the backdrops' check takes 8 by 8 means): a solid iron
    rod is rough enough that two of its periods differ by the limit pixel by pixel."""
    step = np.abs((a[..., 0] * a[..., 3]).mean(axis=1) - (b[..., 0] * b[..., 3]).mean(axis=1)).mean()
    if step > SEAM:
        raise ValueError(f"{name}: a corner or the knot meets its edge with a step of {step:.4f}")


def beside(kind, p, mask):
    """The period next to each corner (or a bar's end) and the knot's right, each paired with the period the window
    repeats there, both lying so that they repeat along a row."""
    if kind == "divider":
        return [(mask[:, 6 * p:7 * p], mask[:, p:2 * p])]
    if kind in ("edge", "fixed"):
        return []
    if kind == "bar":
        m = lengthwise(mask)
        return [(m[:, p:2 * p], m[:, 2 * p:3 * p]), (m[:, 3 * p:4 * p], m[:, 2 * p:3 * p])]
    mid, row = mask[:, 2 * p:3 * p], mask[2 * p:3 * p]
    up = [np.rot90(band) for band in (mask[p:2 * p], mask[3 * p:4 * p], row)]  # the sides, to repeat along a row
    return [(mask[:, p:2 * p], mid), (mask[:, 3 * p:4 * p], mid), (up[0], up[2]), (up[1], up[2])]


def lengthwise(mask):
    """A bar turned to lie along its width (a scrollbar's thumb stands up), to cut and check as one that lies."""
    return np.rot90(mask) if mask.shape[0] > mask.shape[1] else mask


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
    if kind == "fixed":
        return [("", mask, [])]
    if kind == "bar":
        m = lengthwise(mask)
        n = m.shape[1]
        cut = m[:, np.r_[0:p, 2 * p:3 * p, n - p:n]]  # an end, the middle period, an end
        return [("", np.rot90(cut, -1) if m is not mask else cut, [m[:, 2 * p:3 * p]])]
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
        if kind in LONG and max(w, h) // 8 != LONG[kind] * period:
            raise ValueError(f"renders/frames/{piece}.png is {max(w, h) // 8} px long, "
                             f"not {LONG[kind]} periods of {period}")
        size = period if kind == "frame" else min(w, h) // 8  # renders are 8 pixels to one at 100%
        for scale, suffix in ((1, ""), (2, "@2x")):
            mask = make_mask(rgba, K, ref, w // 8 * scale, h // 8 * scale)
            for a, b in beside(kind, period * scale, mask):
                alike(a, b, f"{piece}{suffix}")
            for part, image, repeats in cuts(kind, period, mask, scale):
                for repeat in repeats:
                    seamless(repeat, f"{piece}{part}{suffix}")
                write_png(image, f"{piece}{part}@{size}{suffix}")
                written.append(f"{piece}{part}@{size}{suffix}")
    return written
