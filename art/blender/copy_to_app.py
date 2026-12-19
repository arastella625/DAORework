"""Copies the masks the App draws from export/ into the App, exactly as its manifest lists them (ADR-0052 §2).

Run after export_all.py, with plain Python (no Blender needed):
    python -B copy_to_app.py
Each line of src/DAORework.App/Assets/Ornaments/manifest.txt names a mask without ".png"; it and its @2x copy are
copied. A clip's name ends in what happens ("@96-arrive"), and its @2x comes before that ("@96@2x-arrive"). A .png the manifest no longer lists is removed from that folder, so its masks are always the manifest's; other
files are left alone. It stops, changing nothing, if a listed mask isn't in export/.
"""
import os
import re
import shutil
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
EXPORT = os.path.join(HERE, "export")
ORNAMENTS = os.path.join(HERE, "..", "..", "src", "DAORework.App", "Assets", "Ornaments")
MANIFEST = os.path.join(ORNAMENTS, "manifest.txt")


def listed():
    with open(MANIFEST, encoding="utf-8") as manifest:
        names = [line.strip() for line in manifest if line.strip() and not line.startswith("#")]
    return [re.sub(r"(@\d+)", rf"\1{twice}", name) + ".png" for name in names for twice in ("", "@2x")]


def main():
    files = listed()
    missing = [name for name in files if not os.path.isfile(os.path.join(EXPORT, name))]
    if missing:
        sys.exit("Not in export/ (run export_all.py first):\n  " + "\n  ".join(missing))
    for name in sorted(name for name in set(os.listdir(ORNAMENTS)) - set(files) if name.endswith(".png")):
        os.remove(os.path.join(ORNAMENTS, name))
        print("removed", name)
    for name in files:
        shutil.copyfile(os.path.join(EXPORT, name), os.path.join(ORNAMENTS, name))
    print(f"{len(files)} masks in {os.path.normpath(ORNAMENTS)}")


if __name__ == "__main__":
    main()
