"""Copies the masks the App draws from export/ into the App, exactly as its manifest lists them (ADR-0052 §2), and
the lines of each emblem and icon among them, for the look that draws no masks (ADR-0067 §9).

Run after export_all.py, with plain Python (no Blender needed):
    python -B copy_to_app.py
Each line of src/DAORework.App/Assets/Ornaments/manifest.txt names a mask without ".png"; it and its @2x copy are
copied. A clip's name ends in what happens ("@96-arrive"), and its @2x comes before that ("@96@2x-arrive"). A .png the manifest no longer lists is removed from that folder, so its masks are always the manifest's; other
files are left alone. It stops, changing nothing, if a listed mask, or a drawing's lines, isn't in export/.
"""
import os
import re
import shutil
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
EXPORT = os.path.join(HERE, "export")
ORNAMENTS = os.path.join(HERE, "..", "..", "src", "DAORework.App", "Assets", "Ornaments")
MANIFEST = os.path.join(ORNAMENTS, "manifest.txt")


def names():
    with open(MANIFEST, encoding="utf-8") as manifest:
        return [line.strip() for line in manifest if line.strip() and not line.startswith("#")]


def listed():
    return [re.sub(r"(@\d+)", rf"\1{twice}", name) + ".png" for name in names() for twice in ("", "@2x")]


def lines():
    """export/lines.txt, for the emblems and icons the manifest lists."""
    drawn = {name.split("@")[0] for name in names() if name.startswith(("emblem-", "icon-"))}
    path = os.path.join(EXPORT, "lines.txt")
    if not os.path.isfile(path):
        sys.exit("Not in export/ (run export_lines.py first):\n  lines.txt")
    with open(path, encoding="utf-8") as exported:
        kept = {line.split(" ")[0]: line for line in exported if line.split(" ")[0] in drawn}
    if drawn - set(kept):
        sys.exit("Not in export/lines.txt (run export_lines.py first):\n  " + "\n  ".join(sorted(drawn - set(kept))))
    return [kept[name] for name in sorted(kept)]


def main():
    files = listed()
    missing = [name for name in files if not os.path.isfile(os.path.join(EXPORT, name))]
    if missing:
        sys.exit("Not in export/ (run export_all.py first):\n  " + "\n  ".join(missing))
    drawings = lines()
    for name in sorted(name for name in set(os.listdir(ORNAMENTS)) - set(files) if name.endswith(".png")):
        os.remove(os.path.join(ORNAMENTS, name))
        print("removed", name)
    for name in files:
        shutil.copyfile(os.path.join(EXPORT, name), os.path.join(ORNAMENTS, name))
    with open(os.path.join(ORNAMENTS, "lines.txt"), "w", encoding="utf-8", newline="\n") as out:
        out.writelines(drawings)
    print(f"{len(files)} masks and {len(drawings)} drawings' lines in {os.path.normpath(ORNAMENTS)}")


if __name__ == "__main__":
    main()
