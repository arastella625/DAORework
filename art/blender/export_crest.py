"""Pass 28's crest kit as masks. export_all.py calls export() after marks.blend's render_crest.py has rendered the
kit into renders/crest/, and render_all_marks.py the bare marks.

Writes crest-<shape>-field@<size> and crest-<shape>-rim@<size> for each shape (the field takes the division's two
colours, the rim is laid over it), and crest-charge-<charge>@<size> for each charge: the new oak leaf, and marks the set
already draws bare. For the banner, each charge is sewn into the cloth and hangs with it, so it comes as a pair drawn
from one hanging in the banner's own frame: crest-banner-field-<charge>, the banner's field with that charge's folds
and shade (drawn whole under the charge), and crest-charge-<charge>-stitched, the charge, laid over it as it is,
not placed like the others. Both with the wool alone at 32 and 48 and whole at 128 (ADR-0052 §4). Every size at 1x and
2x, shaded against the plain shield like the marks, since the kit is the same oak, iron and linen. The divisions are
vector shapes, in crest-divisions.json beside this file."""
SIZES = (32, 48, 128)  # beside the profile's name, in the header, and on *Make it mine*
SMALL, BIG = (32, 48), (128,)
SHAPES = ("heater", "round", "kite", "banner")
CHARGES = {  # charge: its render, in renders/
    "oak-leaf": "crest/charge-oak-leaf",
    "lantern": "mark-shield-ready-lantern-bare",
    "candle": "mark-shield-without-your-mods-candle-bare",
    "door": "mark-shield-welcome-open-door-bare",
    "signpost": "mark-shield-one-thing-first-signpost-bare",
    "key": "mark-banner-add-in-key-bare",
    "hammer": "mark-banner-override-hammer-bare",
    "wheel": "mark-banner-runs-in-the-game-wheel-bare",
}


def export(load, middle, save_sizes):
    """Writes every part at every size with export_all.py's own load, middle and save_sizes."""
    ref, written = middle("mark-shield-plain"), []
    for shape in SHAPES:
        for part in ("field", "rim"):
            written += save_sizes(load(f"crest/shape-{shape}-{part}"), "mark", ref, SIZES, f"crest-{shape}-{part}")
    for charge, render in CHARGES.items():
        written += save_sizes(load(render), "mark", ref, SIZES, f"crest-charge-{charge}")
        for drawn, name in ((f"crest/stitched-{charge}", f"crest-charge-{charge}-stitched"),
                            (f"crest/stitched-{charge}-field", f"crest-banner-field-{charge}")):
            written += save_sizes(load(f"{drawn}-small"), "mark", ref, SMALL, name)
            written += save_sizes(load(drawn), "mark", ref, BIG, name)
    return written
