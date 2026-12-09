"""Pass 32's small pictures for the other pages as masks. export_all.py calls export() with its helpers after
marks.blend's render_all_marks.py has rendered the Pictures starter (made by rig_pictures.py) into renders/.

Each is written as export/picture-<name>@<size>.png and @2x, at the size its page shows it beside words that still
say it. Like Pass 27's places they have no body, so no -small; and no -bare, as Korcari shows the words alone
(ART-PASSES 32b, ADR-0052 §6). They're shaded against the plain shield's middle: the same oak, iron and light."""

PICTURES = {  # the render's name after mark-pictures-, and the sizes it shows at
    "a-backup-sealed-scroll": (24,),  # each backup on Saves
    "one-wins-crossed-banners": (24,),  # each file more than one mod changes, beside "<mod> wins"
    "arrange-pennants-on-a-rail": (48,),  # Arrange, on Mods: the order turned-on mods load in
}


def export(load, middle, save_sizes):
    """Every picture at each of its sizes."""
    plain = middle("mark-shield-plain")
    written = []
    for name, sizes in PICTURES.items():
        written += save_sizes(load(f"mark-pictures-{name}"), "mark", plain, sizes, f"picture-{name}")
    return written
