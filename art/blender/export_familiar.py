"""Pass 33's familiar, the ferret, beside export_all.py: each pose's still, its -arrive clip and the -idle loop at rest.
The guide's card shows it at 64 px, the first run at 96 (ADR-0051). It's shaded against the plain shield's middle, as
the places and pictures are, and the clips pass export_all.py's checks (ADR-0057's frames and bytes)."""
POSES = ("at-rest", "speaking", "pointing", "asleep")
SIZES = (64, 96)
# the clip's render name -> (the piece it animates, the still it must end or start on, the plain render, its sizes)
ARRIVE = {f"familiar-{pose}": (f"familiar-{pose}", f"mark-familiars-{pose}", "mark-shield-plain", SIZES)
          for pose in POSES if pose != "at-rest"}
IDLE = {"familiar-at-rest-idle": ("familiar-at-rest", "mark-familiars-at-rest", "mark-shield-plain", SIZES)}


def export(load, middle, save_sizes, export_clips):
    plain = middle("mark-shield-plain")
    written = []
    for pose in POSES:
        written += save_sizes(load(f"mark-familiars-{pose}"), "mark", plain, SIZES, f"familiar-{pose}")
    return written + export_clips(ARRIVE, "arrive") + export_clips(IDLE, "idle")
