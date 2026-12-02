# The clickable mock

A mock of the whole window, drawn from our own art, for the owner to look at before anything is built. The plan for it
is [`docs/MOCK-PASSES.md`](../../docs/MOCK-PASSES.md); the art it draws is planned and recorded in
[`art/blender/ART-PASSES.md`](../blender/ART-PASSES.md).

| File | What it is |
|---|---|
| `src.html` | The mock (header, tabs, Home's states, Mods, every look); the masks go in at `/*ART_JSON*/` |
| `build_mock.py` | Puts the masks from `art/blender/export/` into the page and writes `out/daorework.html`. |

To build it, export the art first (`art/blender/export_all.py`, see `art/blender/ART-NOTES.md`), then:

```
python art/mock/build_mock.py
```

and open `art/mock/out/daorework.html` in a browser. `out/` is never committed, like `export/` (ADR-0052 §1): the page
carries every mask inside it.

Today it is the 0.8 mock (Art Passes 9 and 15). M0 in `docs/MOCK-PASSES.md` grows it into the whole window.
