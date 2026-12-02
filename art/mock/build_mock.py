"""Builds the clickable mock of the window from src.html and the masks export_all.py wrote to art/blender/export/:
each mask goes into the page as a data URL, so out/daorework.html opens on its own. Plain Python 3, no packages.
    python art/mock/build_mock.py
out/ is never committed, like export/ (ADR-0052 §1). See README.md and docs/MOCK-PASSES.md."""
import base64
import json
import os

HERE = os.path.dirname(os.path.abspath(__file__))
EXPORT = os.path.join(HERE, "..", "blender", "export")
OUT = os.path.join(HERE, "out")
HEADLINES = {"mark-welcome": "welcome-open-door", "mark-first": "one-thing-first-signpost",
             "mark-notready": "needs-a-look-nail", "mark-ready": "ready-lantern",
             "mark-without": "without-your-mods-candle"}
TILES = {"roundel-ready": "ready-lantern", "roundel-look": "needs-a-look-nail"}
CRESTS = {"addin": "add-in-key", "override": "override-hammer", "ingame": "runs-in-the-game-wheel"}


def url(name):
    with open(os.path.join(EXPORT, f"{name}.png"), "rb") as f:
        return "data:image/png;base64," + base64.b64encode(f.read()).decode()


def with_bare(key, name, size):
    """A mask and its bare drawing (Korcari's, ADR-0052 §6)."""
    return {key: url(f"{name}@{size}"), f"{key}-bare": url(f"{name}-bare@{size}")}


art = {"band": url("band@80@2x"), **{f"clasp-{c}": url(f"clasp-{c}@34@2x") for c in ("tl", "tr", "br", "bl")}}
for key, mark in HEADLINES.items():
    art.update(with_bare(key, f"mark-shield-{mark}", "64@2x"))
for key, mark in TILES.items():
    art.update(with_bare(key, f"mark-roundel-{mark}", "32@2x"))
for kind, mark in CRESTS.items():  # cards and About at 96; Mods rows at 40
    art.update(with_bare(f"crest-{kind}", f"mark-banner-{mark}", "96@2x"))
    art.update(with_bare(f"crest-{kind}-sm", f"mark-banner-{mark}", "40@2x"))

os.makedirs(OUT, exist_ok=True)
js = "const ART = " + json.dumps(art) + ";"
with open(os.path.join(HERE, "src.html"), encoding="utf-8") as f:
    html = f.read().replace("/*ART_JSON*/", js)
html = "".join(c if ord(c) < 128 else f"&#{ord(c)};" for c in html)  # ASCII only, so any viewer shows it right
with open(os.path.join(OUT, "daorework.html"), "w", encoding="ascii") as f:
    f.write(html)
print("BUILT", len(art), "masks into", os.path.join(OUT, "daorework.html"))
