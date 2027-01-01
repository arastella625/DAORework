"""The emblems and small icons as lines, for the look that draws no masks (Korcari, ADR-0067 section 9): the lists
rig_emblems.py in frames.blend sweeps as wire, written as path data, so the lines and the masks can't drift apart.

export_all.py runs this last; to write the lines alone, without rendering anything:
    blender -b --factory-startup --python-exit-code 1 --python export_lines.py
Nothing is saved back into frames.blend. It writes export/lines.txt, a line for each drawing:
    <name> <grid> | <strokes> | <fills>
the grid's size in pixels, then what is drawn as a line and what is filled, either of which may be empty. A dot is a
filled circle, a fifth larger than the wire's small sphere, whose edge falls away from the light (as Pass 31c measured
them). copy_to_app.py takes the App's share of them."""
import os

import bpy

DOT = 1.2


def number(v):
    return f"{v:.2f}".rstrip("0").rstrip(".")


def path(points, closed):
    return "M" + " L".join(f"{number(x)},{number(y)}" for x, y in points) + (" Z" if closed else "")


def circle(x, y, r):
    n = number(r)
    return f"M{number(x - r)},{number(y)} a{n},{n} 0 1 0 {number(2 * r)},0 a{n},{n} 0 1 0 {number(-2 * r)},0 Z"


def written(name, grid, parts):
    strokes = [path(part[1], part[2]) for part in parts if part[0] == "line"]
    fills = [path(part[1], True) if part[0] == "fill" else circle(part[1], part[2], part[3] * DOT)
             for part in parts if part[0] != "line"]
    return f"{name} {grid} | {' '.join(strokes)} | {' '.join(fills)}".rstrip()


def export(here):
    bpy.ops.wm.open_mainfile(filepath=os.path.join(here, "frames.blend"))
    rig = {"__name__": "rig_emblems"}  # its lists, not its build
    exec(compile(bpy.data.texts["rig_emblems.py"].as_string(), "rig_emblems.py", "exec"), rig)  # noqa: S102 (our own)
    lines = [written(f"emblem-{name}", 32, parts) for name, parts in rig["EMBLEMS"].items()]
    lines += [written(f"icon-{name}", 16, parts) for name, parts in rig["ICONS"].items()]
    os.makedirs(os.path.join(here, "export"), exist_ok=True)
    with open(os.path.join(here, "export", "lines.txt"), "w", encoding="utf-8", newline="\n") as out:
        out.write("\n".join(lines) + "\n")
    return len(lines)


if __name__ == "__main__":
    print("WROTE", export(os.path.dirname(os.path.abspath(__file__))), "drawings as lines")
