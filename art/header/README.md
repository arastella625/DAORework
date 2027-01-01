# The header DAORework comes with

*Sleeping ridge*, painted by the owner in Krita: a dragon asleep on a ridge, who wakes now and then. It's the starter for
*Your own header* ([ADR-0065](../../docs/adr/0065-your-own-header.md) §7), so anyone can open it in Aseprite and paint
over it.

| File | What it is |
|---|---|
| `sleeping-ridge.kra` | The painting, 4096 by 256. The eyes' four stages are in *G - eyes*. |
| `sleeping-ridge.aseprite` | What the App carries, 1024 by 64: made by the scripts, never by hand. |
| `export_layers.py`, `make_dragon.py` | Make the second from the first. |

After changing the painting, from this folder:

    kritarunner -s export_layers
    python make_dragon.py

The layers, bottom to top: `far` (the hills and smoke) and `air` (the specks) drift, `dragon` stays in the middle, and
`ground` (the rubble) repeats and stays put. The timing is in `make_dragon.py`: one waking as the owner set it, and naps
that bring the sleep between wakings to 30, 50, 40 and 60 seconds. The script also fades the smoke in over the top 29
rows, so it has no straight edge there; the painting keeps its own.
