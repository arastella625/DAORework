"""Step 1 of 2: has Krita write sleeping-ridge.kra's parts to art/header/layers/, one raw picture each. The .kra is only
read. Run it from this folder, with Krita's own script runner (it comes with Krita):
    kritarunner -s export_layers
Then: python make_dragon.py"""
import os

from krita import Krita

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "layers")
EYES = {"closed": ["eye closed detail"], "barely": ["eye barely open"], "half": ["eye half open"], "open": ["eye open detail", "eye shape"]}


def show(nodes, names):
    for name, node in nodes.items():
        node.setVisible(name in names)


def children(node):
    return {child.name(): child for child in node.childNodes()}


def __main__(args=None):
    os.makedirs(OUT, exist_ok=True)
    krita = Krita.instance()
    krita.setBatchmode(True)
    ridge = krita.openDocument(os.path.join(HERE, "sleeping-ridge.kra"))

    def write(name):
        ridge.refreshProjection()
        ridge.waitForDone()
        with open(os.path.join(OUT, name + ".bgra"), "wb") as f:
            f.write(bytes(ridge.pixelData(0, 0, ridge.width(), ridge.height())))

    groups = {node.name(): node for node in ridge.topLevelNodes()}
    near = children(groups["NEAR"])
    shown = [name for name, node in near.items() if node.visible()]
    write("whole")
    show(groups, ["Header colour (view only)"])
    write("header")
    show(groups, ["FAR"])
    write("far")
    show(groups, ["AIR particles"])
    write("air")
    show(groups, ["NEAR"])
    show(near, ["TINT near", "CG - rubble"])
    write("ground")
    show(near, [name for name in shown if name != "CG - rubble"])
    for stage, layers in EYES.items():
        show(children(near["G - eyes"]), layers)
        write("dragon-" + stage)
    ridge.setModified(False)
    ridge.close()
