"""Builds the clickable mock of the window: src/'s parts, the looks' colours read from the app's own themes, and the
masks export_all.py wrote to art/blender/export/, all in one page, out/daorework.html, that opens on its own.
    python art/mock/build_mock.py [<export folder>]
Plain Python 3, no packages. out/ is never committed, like export/ (ADR-0052 section 1). See README.md."""
import base64
import json
import os
import re
import struct
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
EXPORT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "..", "blender", "export")
THEMES = os.path.join(HERE, "..", "..", "src", "DAORework.App", "Themes")
OUT = os.path.join(HERE, "out")
CSS = ("bench", "window", "art", "home", "mods", "about", "overlaps", "arrange", "pages", "guide", "header", "settings", "controls", "shell", "later", "narrow")
JS = ("state", "art", "emblems", "pictures", "pieces", "library", "home", "guide", "mods", "about",
      "arrange", "overlaps", "aseprite", "header", "looks", "settings", "first", "fixes", "saves", "history", "add", "sheet", "crest", "later", "shell", "app")
LOOKS = {"witch": "WitchOfTheWilds", "blood": "BloodAndShadow", "fade": "TheFade", "korcari": "Korcari"}
METAL = {"witch": "#B89A62", "blood": "#C79A5B", "fade": "#9A92C6", "korcari": "#B89A62"}  # a crest's field
TOKENS = {"bg": "Background", "surface": "Surface", "raised": "SurfaceRaised", "border": "Border",
          "border-strong": "BorderStrong", "text": "TextPrimary", "text2": "TextSecondary", "heading": "Heading",
          "accent": "Accent", "on-accent": "OnAccent", "accent-text": "AccentText", "accent2": "AccentSecondary",
          "success": "Success", "warning": "Warning", "danger": "DangerText", "focus": "FocusGlow"}
SHIELDS = ("welcome-open-door", "one-thing-first-signpost", "needs-a-look-nail", "ready-lantern",
           "without-your-mods-candle", "applying-doors-shut", "applied-barred-door", "play-doors-flung-open")
BANNERS = ("add-in-key", "override-hammer", "runs-in-the-game-wheel")
ROUNDELS = ("ready-lantern", "needs-a-look-nail")
SHOWN = {"welcome-open-door": 128}  # a headline mark shows at 96, but Welcome's
DOORS = (("applying-doors-shut", 64), ("applying-doors-shut", 128), ("applied-barred-door", 64),
         ("play-doors-flung-open", 128))  # these show smaller or larger too
HALLS = ("one-lit", "two-lit", "three-lit")
CHARGES = ("oak-leaf", "lantern", "candle", "door", "signpost", "key", "hammer", "wheel")  # a crest's symbols


def with_bare(piece, size):
    """A mark's mask and its bare drawing (Korcari's, ADR-0052 section 6)."""
    return [f"{piece}@{size}", f"{piece}-bare@{size}"]


def masks():
    """The name of every mask and strip the mock draws, as export/ has it at 1x."""
    names = [n for m in SHIELDS for n in with_bare(f"mark-shield-{m}", SHOWN.get(m, 96))]
    names += [n for m, size in DOORS for n in with_bare(f"mark-shield-{m}", size)]
    names += [n for m in BANNERS for size in (40, 96) for n in with_bare(f"mark-banner-{m}", size)]
    names += [n for m in ROUNDELS for n in with_bare(f"mark-roundel-{m}", 32)]
    names += [n for m in ("unlit", *HALLS) for n in with_bare(f"mark-hall-{m}", 120)]
    names += [f"mark-shield-{m}@{SHOWN.get(m, 96)}-arrive" for m in SHIELDS]
    names += [f"mark-banner-{m}@40-arrive" for m in BANNERS]
    names += [f"mark-hall-{m}@120-arrive" for m in HALLS]
    names += ["mark-shield-ready-lantern@96-idle", "mark-shield-without-your-mods-candle@96-idle",
              "mark-shield-play-doors-flung-open@128-arrive",
              "mark-shield-applying-doors-shut@64-undo", "mark-shield-applied-barred-door@24"]
    names += [f"place-{p}@120" for p in ("no-mods-yet-empty-bookcase", "nothing-overlaps-two-keys-in-two-locks",
                                         "no-backups-yet-blank-ledger", "no-game-found-yet-compass-on-a-map")]
    names += ["picture-a-backup-sealed-scroll@24", "frame-card@16", "frame-sheet@24", "edge-header@6",
              "edge-change-banner@6", "switch-groove-gilt@26",
              "switch-knob-gilt@18", "check-box-gilt@20", "check-tick-gilt@20", "chevron-gilt@10", "tab-gilt-knot@8",
              "tab-gilt-rule@8"]
    names += [f"crest-{s}-rim@128" for s in ("heater", "round", "kite", "banner")]
    names += [f"crest-{s}-field@128" for s in ("heater", "round", "kite")]
    names += [f"crest-{n}@128" for c in CHARGES for n in (f"charge-{c}", f"charge-{c}-stitched", f"banner-field-{c}")]
    names += ["icon-folder@20", "icon-search@20", "icon-info@20", "icon-warning@20", "icon-ok@20", "emblem-history@32", "emblem-saves@32"]
    names += [f"icon-{i}@16" for i in ("undo", "warning", "opens-outside", "close", "lock")]
    names += ["picture-one-wins-crossed-banners@24", "picture-arrange-pennants-on-a-rail@48", "radio-ring-iron@20", "radio-dot@8", "check-box-iron@20", "check-tick-iron@20"]
    names += [f"emblem-{tab}@20" for tab in ("home", "mods", "fixes", "saves", "history", "settings")]
    return names + [f"backdrop-{look}-{layer}@64" for look in ("witch", "blood", "fade")
                    for layer in ("far", "near", "air")]


def read(name):
    with open(os.path.join(EXPORT, name + ".png"), "rb") as f:
        return f.read()


def url(png):
    return "data:image/png;base64," + base64.b64encode(png).decode()


def art():
    """Each mask's size (and a strip's frames) for the script, and the class that draws it at 1x or 2x."""
    sizes, css = {}, []
    for name in masks():
        piece, _, rest = name.partition("@")
        size, _, clip = rest.partition("-")
        one, two = read(name), read(f"{piece}@{size}@2x" + (f"-{clip}" if clip else ""))
        width, height = struct.unpack(">II", one[16:24])
        key = name.replace("@", "-")
        frame = sizes.get(f"{piece}-{size}", [width])[0] if clip else width  # a still comes before its strip
        sizes[key] = [frame, height] + ([width // frame] if clip else [])
        css.append(f'.m-{key}{{--m:url("{url(one)}")}}\n:is(.app[data-dpi="2"] .m-{key},.hi.m-{key}){{--m:url("{url(two)}")}}')
    return sizes, "\n".join(css)


def kit():
    """The controls' edges as --k-* properties, so one rule draws every button's (controls.css)."""
    one, two = [], []
    for name in ("button-gilt@8", "button-iron@8", "button-main-gilt@8", "button-main-iron@8", "progress-iron@8"):
        key = "--k-" + name.replace("@", "-")
        one.append(f'{key}:url("{url(read(name))}")')
        two.append(f'{key}:url("{url(read(name + "@2x"))}")')
    return f'.app{{{";".join(one)}}}\n.app[data-dpi="2"]{{{";".join(two)}}}'


def looks():
    css = []
    for look, theme in LOOKS.items():
        with open(os.path.join(THEMES, theme + ".axaml"), encoding="utf-8") as f:
            colours = dict(re.findall(r'x:Key="(\w+)Color">(#[0-9A-Fa-f]{6})<', f.read()))
        props = "; ".join(f"--{k}: {colours[v]}" for k, v in TOKENS.items()) + f"; --metal: {METAL[look]}"
        also = ', .app[data-look="custom"]' if look == "witch" else ""
        css.append(f':is(.app, .look-pic)[data-look="{look}"]{also} {{ {props}; }}')
    return "\n".join(css)


def part(kind, name):
    with open(os.path.join(HERE, "src", kind, f"{name}.{kind}"), encoding="utf-8") as f:
        return f.read()


def build():
    sizes, drawn = art()
    css = "\n".join([looks(), kit(), *(part("css", n) for n in CSS), drawn])
    with open(os.path.join(HERE, "starter", "header-starter.aseprite"), "rb") as f:
        starter = base64.b64encode(f.read()).decode()
    js = "\n".join([f"const ART = {json.dumps(sizes)};", f'const STARTER_FILE = "{starter}";', *(part("js", n) for n in JS)])
    with open(os.path.join(HERE, "src", "page.html"), encoding="utf-8") as f:
        page = f.read().replace("/*CSS*/", css).replace("/*JS*/", js)
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, "daorework.html")
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(page)
    print("BUILT", len(sizes), "masks,", os.path.getsize(path) // 1000, "KB,", path)


if __name__ == "__main__":
    build()
