# 19 -- HUD reference study: That's Not My Neighbor

**Status:** study, v130.14. Written against the doorman's screen of *That's Not My Neighbor*
(Nacho Sama, 2024) and against OUR hud at `Core/Rules/HudRules.cs`.

**How to read this:** every claim about the reference is something visible on its screen; every
claim about us is a number from `tools/comp/preview_hud.py`, which draws our own `HudRules`
rectangles over our own desk art. The comparison picture is `art/preview/hud-vs-reference.png`.
If a line here ever disagrees with that picture, the picture is right and this file is stale.

---

## 1. What the reference actually is

One screen. No minimap, no toolbar, no journal tab, no inventory. The entire game is a single
composed image of a doorman's booth, and every interaction is a physical object in that image.

**The screen is a ROOM, and the HUD is the room's furniture.** Nothing floats. There is no
`Canvas` in the modern sense: the calendar is taped to the wall at an angle, the checklist is a
sheet lying on the desk, the floor folders are three cardboard tabs hanging on the right wall,
the door buttons are a small panel bolted to the desk's right corner. Even the PAUSE control is a
yellowed placard stuck in the top-left corner with a drawn pause glyph -- it reads as a sign in
the room, not as UI chrome.

**The composition is five zones, and they are FIXED:**

| zone | what is in it | share of screen |
|---|---|---|
| SECURITY WINDOW (centre) | the visitor, behind glass, framed in a heavy dark surround | 26% |
| HATCH + DOCUMENT (centre-bottom) | the slot the paperwork comes through, then the papers on the desk | 10% |
| LEFT RAIL | rotary phone, emergency button, danger sign, calendar, D.D.D. card | 17% |
| RIGHT RAIL | three floor folders, each a tab with a hand-written label | 12% |
| DOOR BUTTONS (right-bottom) | one panel: green lock, red lock | 3% |

Total furniture: 68% of the screen. The centre 26% is the visitor and nothing else ever covers it.

**Textural language.** One font, hand-lettered and slightly wobbly, used for EVERYTHING: the
pause placard, the folder labels, the checklist, the calendar. Line weights vary deliberately
between rooms, characters and menus. Colours are warm and dirty -- the wall is a bruised maroon,
the paper is aged cream, the only saturated things in the frame are the two door buttons (green
and red) and the red emergency button. **Saturation is reserved for the decisions.**

**The checklist gate.** Four aspects -- `* ID`, `* Appearance`, `* Entry request`,
`* Is it on today's list?` -- each with two hand-drawn boxes, a tick column and a cross column.
The door buttons are **not reachable** until all four are answered. That is the whole game loop,
and it is a piece of paper.

**How the reference handles a decision.** Two symmetrical objects, side by side, same size, no
text on either: a yellow-green padlock and a red padlock. You learn them once. After that the
decision is a shape and a colour, in the same place, every time. No button ever says "APPROVE".

---

## 2. What we already do the same

Genuinely the same idea, arrived at separately -- worth stating so we do not "fix" it:

- **The HUD is painted into one texture and drawn in the room's canvas space.** One 480x270 layer,
  point-filtered, integer coordinates. A state change is one texture upload. (The reference is a
  Unity/Godot room composite; same discipline, same reason.)
- **Objects, not prose.** `HudId` is a list of things you click. The reference has no text legend
  either.
- **Two decision pads, side by side, at the bottom.** APPROVE and REJECT at `y=240`, 74x24 each.
- **The middle band stays empty.** `MiddleX0..X1 / Y0..Y1 = 120..380 / 40..230`; a test asserts no
  object crosses it. The reference's window is likewise never covered.
- **Shape before number.** Five pips before a score; a band word between them.

## 3. Where we differ, and what it costs

### 3.1 Our furniture is 9% of the screen where theirs is 68%

`preview_hud.py` measures our nine objects at **11,860 px = 9.2%** of the canvas. That is not a
problem by itself -- our room is darker and emptier on purpose. The problem is *what those pixels
are*: eight of our nine objects are **rectangular plates with a word on them**, floating at the
frame's edge with nothing behind them.

The reference's objects are objects. A plate saying "ALERTS" is a label; a red button on the wall
is a button. **Every one of our 9.2% is text on a rectangle.** That is the single largest
difference and it is a drawing problem, not a layout problem.

### 3.2 Everything of ours is in the bottom-left and the top corners -- the reference builds RAILS

Ours, as rects:

```
SHIFT PLATE    (6,26)   74x16      SECURITY BOARD (372,6)   102x30
LETTER tray    (same rect as the shift plate -- see 3.3)
FLAG 1..5      (6,46+)  18x13 each ALERTS (406,40) 32x12   HELP (442,40) 32x12
APPROVE        (6,240)  74x24       CONTINUE     (386,240)  88x24
REJECT         (86,240) 74x24
```

The reference has a **left rail** (wall furniture, floor to ceiling) and a **right rail** (the
folder tabs). Ours has two small corner clusters and a 250-px-wide empty band between them at the
bottom and the top. The screen reads as *corners*, not as a room.

The cheapest structural fix, and the one this study recommends: **give the flags their own rail.**
They are already at `x=6`, stacked, five of them -- they are 60% of a rail and they are drawn as
flat tabs. Draw them as a hanging card index on the left wall (paper stock, a hole and a string,
a slight rotation per tab like the reference's floor folders) and they stop being HUD and start
being furniture. That is one sprite-painting job, no layout change, no new tests.

### 3.3 One real bug this study found

`HudRules` places `HudId.Letter` at `PlateX, PlateY` -- **the same rect as the SHIFT PLATE**
(`6,26,74,16`). In the desk state the plate reads `day/subject/name`; in the letter state the same
rect becomes the `CLOSE FILE` button. The header comment says the readings "get their own band and
no plate; an object drawn on top of them would be two things in one place (the first draft did
exactly that and the render showed LETTER inside SUBJECT 2/4)".

It is still two things in one place: `ReadY1 = 6` and `ReadY2 = 16` are painted text rows, and
`PlateY = 26` sits directly under them, so they clear each other by 10 px -- but the plate *is* an
object and the readings sit immediately above it with no plate of their own. It reads as one unit
that changes identity when the letter opens. Either they are a plate that also acts (fine, say so)
or the readings need a visible home. Compare the reference: the day counter is a calendar ON THE
WALL, never a button, and it never becomes one.

### 3.4 We have no gate. The reference's whole loop is a gate.

In the reference you cannot touch the door until the checklist is complete, and the checklist's
four aspects map onto the game's four questions. Our equivalent exists (`paperwork_flags_close_and_pay_trust`,
flag +4 / -6, stamp freezes the flags) but **the HUD never shows the gate**. APPROVE and REJECT
are drawn identically whether or not the player has read the letter.

That is a missed HUD opportunity that costs nothing in rules: draw the two stamp pads **greyed
until the letter has been opened** (we already have a documented "grey means dead" state). The
reference proves players read that language instantly.

### 3.5 Saturation budget

The reference's only saturated pixels are the two door locks and the emergency button. Ours spends
cyan on the APPROVE pad, cyan on CONTINUE, amber on REJECT, amber on every set flag, and cyan on
the security board. **APPROVE and CONTINUE are the same colour** (`cyan_2` / `cyan_3`), which is
the one collision worth removing: they are different actions with different weight.

Recommended budget, using the palette we already have:
* `cyan` -- only the take-an-action pads (APPROVE, CONTINUE). Keep.
* `amber` -- only REJECT and a SET flag. Keep.
* everything else (board, plate, readings, plaques, flags unset) -- `steel` / `wall` / `paper`
  stock, i.e. **no chroma at all**. This is the reference's actual rule and it would make the two
  coloured things in our frame mean something.

### 3.6 Type

The reference uses one hand-lettered font for the pause placard, the folder labels, the checklist
AND the calendar. We draw the HUD with the 5x7 monitor atlas -- the same font as the CRT -- which
is correct for anything printed BY the computer and wrong for anything printed by a HUMAN (the
shift plate, the folder tabs, the sticky notes). The `fonts` folder in the kit exists for this.

---

## 4. The order list

Derived from the above, cheapest first, each one a self-contained change with a way to check it.
**None of these change a rule, a test's intent, or the desk layout.**

| # | change | where | how we know it worked |
|---|---|---|---|
| 1 | Draw the five FLAG tabs as a wall card index (paper stock, hole+string, 1 px rotation each) instead of magenta-outline tabs | `art/kit/menu/`, `GameHudObjects` | screenshot at 2x: the tabs read as objects with a shadow, not as rects |
| 2 | Grey APPROVE / REJECT until the letter is open | `HudRules.State` | gate: pads are `void`/`steel` while `!letterOpen`, `cyan`/`amber` after |
| 3 | Spend chroma only on the two pads: board, plate, readings, plaques move to steel/paper stock | `HudRules.Colour` | new gate: at most N chromatic keys on screen at once |
| 4 | Human-lettered face for the shift plate, the flags and the plaques (keep 5x7 for the CRT) | `fonts/`, `IGlyphSource` | the plate's glyph boxes are inked; a test that the two fonts never mix on one surface |
| 5 | Decide what the shift plate IS when the letter opens (see 3.3) | `HudRules` | no object shares a rect with painted text |
| 6 | Right rail: give ALERTS and HELP a small bracket/rail so the right edge has a spine | `art/kit/menu/` | the right edge reads as a strip at 1x, without reading the words |

Item 1 is the one that changes how the screen *feels* and it is the least code. Item 3 is the one
that makes the HUD stop competing with the applicant's face.

---

## 5. What NOT to take from the reference

- **Its palette.** Bruised maroon + aged cream is right for a 1955 lobby; we are a dying office at
  night with a CRT, and our cold-vs-warm light study (`16-light-study.md`) already sets that.
- **Its font size.** Its text is big because its screen is 1020x478 equivalent and reading it is
  the gameplay. Our 480x270 has 5x7 glyphs because the desk must stay legible at 1x.
- **Its camera.** It never moves. We have a lamp, a tube and a clock that move light; that is our
  advantage and flattening the room to match their composition would throw it away.

---

## 6. Evidence

* `art/preview/hud-vs-reference.png` -- the two screens side by side at 2x, the reference's five
  zones outlined in blue, our nine objects filled magenta.
* `art/preview/hud-map.png` -- our own HUD rects over our own desk, labelled, with the middle band
  marked.
* `tools/comp/preview_hud.py` -- the tool. It reads our `desk_layout.json` and our `HudRules`
  constants, so it cannot drift from the game without someone noticing.
