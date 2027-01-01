# The clickable mock

A mock of the whole window, drawn from our own art, for the owner to look at before anything is built. The plan for it
is [`docs/MOCK-PASSES.md`](../../docs/MOCK-PASSES.md); the art it draws is planned and recorded in
[`art/blender/ART-PASSES.md`](../blender/ART-PASSES.md).

To build it, export the art first (`art/blender/export_all.py`, see `art/blender/ART-NOTES.md`), then:

```
python art/mock/build_mock.py
```

and open `art/mock/out/daorework.html` in a browser. Name another export folder after it to use that one's art, such
as another worktree's. `out/` is never committed, like `export/` (ADR-0052 §1): the page carries every mask inside it.

| Part of `src/` | What it is |
|---|---|
| `page.html` | The switches, and the window's bare bones |
| `js/art.js`, `css/art.css` | The art: one hard-light drawing for every mask, clip, frame and backdrop (ADR-0052 §3) |
| `js/state.js`, `js/app.js` | What the switches offer, which tab shows, what a click does |
| `js/shell.js`, `css/shell.css`, `css/controls.css` | The header, tabs, change banner and the kit's controls |
| `js/home.js`, `mods.js`, `about.js`, `arrange.js`, `overlaps.js` | Home and Mods, a part each |
| `js/first.js`, `js/guide.js` | The first run, and the cozy guide, done by hand |
| `js/header.js`, `js/aseprite.js` | Your own art behind the header, and the reader for an `.aseprite` file |
| `js/fixes.js`, `saves.js`, `history.js`, `css/pages.css` | Fixes, Saves and History |
| `js/add.js` | Mods on their way in: added, taken over, moved from Vortex; and a change that stopped |
| `js/settings.js`, `js/looks.js`, `css/settings.css` | Settings, and its looks |
| `js/crest.js`, `js/later.js`, `css/later.css` | What comes after 1.0 |
| `js/library.js`, `pictures.js`, `pieces.js`, `sheet.js` | The made-up mods, shared pieces, the preview sheet |

- **The looks' colours are read from the app's themes** when it's built, so the mock can't drift from them.
- **`starter/header-starter.aseprite`** is a header to open in Aseprite and paint over; `make_starter.py` writes it.
- **A new picture** goes in `masks()` in `build_mock.py`, then `ink(name, size, tint)` draws it wherever it's wanted.
  In Korcari it draws the bare mark, or nothing if there is none (ADR-0052 §6).
- **Where it differs from the app:** a loop doesn't rest while its window is in the background, as ADR-0057 §3 has the
  app's do, and the backdrop isn't dimmed for a custom look's contrast (ADR-0058 §5).
