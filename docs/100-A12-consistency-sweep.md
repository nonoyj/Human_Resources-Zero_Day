# 100 -- A12: THE CONSISTENCY SWEEP

Asked for in the player's own words: *"the fixing of the overall art in order to make them consistent (if there
are problems still after run through)"*. The row in `docs/95` called for *"a consistency sheet: one sheet showing
every sprite at its drawn size, then a written list of the disagreements"*, and that is what this is.

Sheet: `proof/A12-consistency-sheet.png` (the desk bin beside the ghost bin). Mug pair: `proof/A12-mug-drawn-vs-ghost.png`. The desk itself, as drawn: `proof/A12-desk-as-drawn.png`.

## 1. What was measured, and how

| question | how it was measured | result |
|---|---|---|
| is every pixel a palette colour, with hard alpha? | every visible pixel compared against `palette.json` | **0 off-palette pixels, 0 semi-transparent pixels** across all 100 kit sprites |
| does anything duplicate another file? | sha256 of every png | **1 pair**: `desk/lamp_M.png` == `menu/lamp.png` |
| does every object take its light from the same side? | mean luma, left half against right half, brightest 2% excluded so a specular cannot decide it | **yes**: 8 of 9 props are rimmed on the LEFT, which is where the window key is; the lamp and the mug are the strongest (L-R +10.6, +7.4) |
| is the same object drawn at two sizes? | every sprite's ink bounding box | **five monitors at five sizes**, and the mug at two |
| does every sprite the bundle ships get drawn? | manifest x desk layout x a search of every `.cs` | **88 of 127 ship and are drawn by nothing** |

## 2. The one real defect: two paintings of one object, and one of them is dead weight

The desk places **seven** sprites. The mug, the keyboard, the mouse, the papers and the clipboard are not among
them -- they are painted **into** `desk_slab_M.png`. And the kit also ships `props_coffee.png`,
`props_keyboard.png`, `props_mouse.png`, `props_papers.png` and `props_clipboard.png`, which draw the same objects
**again, at other sizes**:

    the mug in the slab    26x30, 960 ink px, 46.6 luma
    props_coffee.png       30x38, 456 ink px, 71.9 luma

From outside the project nothing says which of the two the player is looking at. That is exactly the class of
fault A12 exists to catch, and it is BUG-234.

## 3. What the sweep recommends, and what it needs from him

`art/kit/unused.json` now lists **all 88** undeclared sprites with a written reason for each, and **17** are
recommended for deletion:

* **6 props** -- coffee, keyboard, mouse, papers, clipboard, junk. Superseded by the slab, and the junk is the mess
  he asked to be *removed* from the game version in `orders/04`.
* **3 old desk rig pieces** -- `monitor_big` (a third size of the same monitor), `monitor_stand`, `props_desk_M`
  (the 68 px slab that `desk_slab_M` replaced).
* **1 furniture piece** -- `table_and_chair`, from the composition before the slab.
* **14 portraits** -- a 96x96 painting of every applicant. The desk draws the 192x216 strip; no screen uses a
  portrait. Deleting them also deletes the generator that draws them.

The other 71 are kept **with their reason**, and the reasons are not decoration: the applicant strips are chosen at
runtime from the manifest, the sweep pages are loaded by a BUILT key (`"sweep/sweep_" + floor`), the icons and
nine-slices are references for plates the HUD paints from the rules layer, and `server_rack` / `wall_labels` /
`wall_monitors` are A08's first assets.

## 4. What is gated now, so this cannot go quiet again

`tools/check_ghosts.py`: **a sprite is drawn or it is declared.** A new png that no layout row and no code path
names **fails the suite** until somebody writes down what it is for. The declared list may shrink every round; it
may not grow in silence. Proven by planting `art/kit/desk/zz_probe.png` -- the gate failed on it by name -- and
restoring.

## 5. What this round did not do

No art was redrawn and nothing was deleted yet: `art/kit/unused.json` records the recommendation, and a deletion
is his call because four of the seventeen are pieces a later feature (A08's walk) may still want. A12 is a REVIEW
first -- that was the row's own plan -- and the deleting is the smallest next step.
