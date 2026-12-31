"""Makes the App's Windows icon from one of our own marks: src/DAORework.App/Assets/DAORework.ico.

Run after export_all.py, with plain Python and Pillow (no Blender needed):
    python -B export_icon.py                    the mark below
    python -B export_icon.py --export <folder>  from another copy's export/

An icon can't follow the look, as Windows reads it from the file, so it has one fixed colour: the gilt of our looks'
headings. The mark is tinted as the App tints it, with hard light (ADR-0052 §3), and below 48 pixels it's the small
drawing, with no fine detail (ADR-0052 §4). To change the mark, change MARK and run it again.
"""
import argparse
import os

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ICON = os.path.join(HERE, "..", "..", "src", "DAORework.App", "Assets", "DAORework.ico")
MARK = "mark-shield-ready-lantern"
GILT = (0xC9, 0xA9, 0x6E)
SIZES = (16, 20, 24, 32, 40, 48, 64, 128, 256)
FIRST_BIG = 48


def hard_light(grey, colour):
    """50% leaves the colour alone, darker darkens it and lighter lightens it."""
    part = grey / 255
    return round(2 * colour * part if part <= 0.5 else 255 - 2 * (255 - colour) * (1 - part))


def tinted(mask, colour):
    grey, alpha = mask.convert("LA").split()
    return Image.merge("RGBA", [grey.point([hard_light(g, part) for g in range(256)]) for part in colour] + [alpha])


def picture(export, mark, size, colour=GILT):
    """The mark as large as the icon allows, in its middle."""
    drawing = "128@2x" if size >= FIRST_BIG else "46@2x"
    with Image.open(os.path.join(export, f"{mark}@{drawing}.png")) as mask:
        art = tinted(mask, colour)
    art = art.crop(art.getchannel("A").getbbox())
    scale = size / max(art.size)
    art = art.resize([max(1, round(side * scale)) for side in art.size], Image.Resampling.LANCZOS)
    icon = Image.new("RGBA", (size, size))
    icon.paste(art, ((size - art.width) // 2, (size - art.height) // 2))
    return icon


def main():
    options = argparse.ArgumentParser()
    options.add_argument("--export", default=os.path.join(HERE, "export"))
    export = options.parse_args().export
    pictures = [picture(export, MARK, size) for size in SIZES]
    pictures[-1].save(ICON, sizes=[(size, size) for size in SIZES], append_images=pictures[:-1])
    print(f"{MARK} at {', '.join(map(str, SIZES))} in {os.path.normpath(ICON)}")


if __name__ == "__main__":
    main()
